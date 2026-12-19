using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Shoko.Abstractions.Config;
using Shoko.Abstractions.Extensions;
using Shoko.Abstractions.Metadata.Anidb;
using Shoko.Abstractions.Video;
using Shoko.Abstractions.Video.Services;
using Shoko.Plugin.InterimRelease.Configuration;
using Shoko.Plugin.InterimRelease.Models;

namespace Shoko.Plugin.InterimRelease.Services;

/// <summary>
/// Resolves the parent AniDB anime ID for a video file by inspecting
/// already-linked sibling files in the same managed folder directory.
/// </summary>
public class SiblingSeriesResolver
{
    private readonly ILogger<SiblingSeriesResolver> _logger;

    private readonly IVideoService _videoService;

    private readonly ConfigurationProvider<InterimReleaseConfiguration> _configurationProvider;

    /// <summary>
    /// Initializes a new instance of <see cref="SiblingSeriesResolver"/>.
    /// </summary>
    public SiblingSeriesResolver(
        ILogger<SiblingSeriesResolver> logger,
        IVideoService videoService,
        ConfigurationProvider<InterimReleaseConfiguration> configurationProvider
    )
    {
        _logger = logger;
        _videoService = videoService;
        _configurationProvider = configurationProvider;
    }

    /// <summary>
    /// Attempts to infer an AniDB anime ID from already-linked sibling files
    /// sitting in the same directory as <paramref name="targetFile"/>.
    /// </summary>
    /// <param name="targetFile">The unrecognized video file location.</param>
    /// <param name="excludeProviderName">Provider name to ignore so temporary links do not reinforce each other.</param>
    /// <returns>The inferred series match, or <c>null</c> if no unambiguous match was found.</returns>
    public SiblingSeriesMatch? Resolve(IVideoFile targetFile, string excludeProviderName)
    {
        if (!targetFile.IsAvailable)
            return null;

        var config = _configurationProvider.Load();
        var directory = GetRelativeDirectory(targetFile.RelativePath);

        var resolved = ResolveInDirectory(targetFile, directory, excludeProviderName, config);
        if (resolved is not null)
            return resolved;

        if (config.CheckParentFolderFallback && directory != "/")
        {
            var parentDirectory = GetRelativeDirectory(directory.TrimEnd('/'));
            _logger.LogDebug(
                "No sibling series match in {Directory}; checking parent folder {ParentDirectory} for {FileName}.",
                directory,
                parentDirectory,
                targetFile.FileName
            );
            return ResolveInDirectory(targetFile, parentDirectory, excludeProviderName, config);
        }

        return null;
    }

    private SiblingSeriesMatch? ResolveInDirectory(
        IVideoFile targetFile,
        string directoryPrefix,
        string excludeProviderName,
        InterimReleaseConfiguration config
    )
    {
        var prefix = directoryPrefix == "/" ? "/" : directoryPrefix + "/";
        var candidates = _videoService.GetVideoFilesInManagedFolder(targetFile.ManagedFolder, prefix);

        var counts = new Dictionary<int, int>();
        var localAnimeById = new Dictionary<int, IAnidbAnime>();

        foreach (var sibling in candidates)
        {
            if (sibling.VideoID == targetFile.VideoID)
                continue;

            // Only consider direct children of the directory so nested folders
            // belonging to different shows do not pollute sibling consensus.
            if (!string.Equals(GetRelativeDirectory(sibling.RelativePath), directoryPrefix, StringComparison.Ordinal))
                continue;

            var siblingVideo = sibling.Video;
            if (siblingVideo.IsIgnored || !siblingVideo.IsRecognized)
                continue;

            // Never trust our own temporary links as ground truth.
            if (string.Equals(siblingVideo.ReleaseInfo?.ProviderName, excludeProviderName, StringComparison.Ordinal))
                continue;

            foreach (var (animeId, localAnime) in GetAnidbAnimeInfo(siblingVideo))
            {
                counts[animeId] = counts.TryGetValue(animeId, out var existing) ? existing + 1 : 1;
                if (localAnime is not null && !localAnimeById.ContainsKey(animeId))
                    localAnimeById[animeId] = localAnime;
            }
        }

        if (counts.Count == 0)
        {
            _logger.LogInformation(
                "No linked AniDB siblings found in {Directory} for {FileName} (checked {CandidateCount} file(s) under prefix {Prefix}).",
                directoryPrefix,
                targetFile.FileName,
                candidates.Count,
                prefix
            );
            return null;
        }

        if (config.RequireUnambiguousSeries && counts.Count > 1)
        {
            _logger.LogInformation(
                "Multiple AniDB series ({SeriesList}) found among siblings in {Directory} for {FileName}; skipping ambiguous folder.",
                string.Join(", ", counts.Select(kvp => $"{kvp.Key}:{kvp.Value}")),
                directoryPrefix,
                targetFile.FileName
            );
            return null;
        }

        var best = counts.OrderByDescending(kvp => kvp.Value).First();
        if (best.Value < config.MinimumSiblingCount)
        {
            _logger.LogInformation(
                "Best sibling series {AnimeID} in {Directory} for {FileName} only has {Count} linked file(s), below minimum {Minimum}.",
                best.Key,
                directoryPrefix,
                targetFile.FileName,
                best.Value,
                config.MinimumSiblingCount
            );
            return null;
        }

        _logger.LogInformation(
            "Inferred AniDB anime {AnimeID} for {FileName} from {Count} linked sibling(s) in {Directory}.",
            best.Key,
            targetFile.FileName,
            best.Value,
            directoryPrefix
        );

        localAnimeById.TryGetValue(best.Key, out var anime);
        return new SiblingSeriesMatch(best.Key, anime, best.Value, directoryPrefix);
    }

    private static IEnumerable<(int AnimeId, IAnidbAnime? LocalAnime)> GetAnidbAnimeInfo(IVideo video)
    {
        var seen = new HashSet<int>();

        foreach (var series in video.Series)
        {
            if (series.AnidbAnimeID > 0 && seen.Add(series.AnidbAnimeID))
                yield return (series.AnidbAnimeID, series.AnidbAnime);
        }

        if (seen.Count > 0 || video.ReleaseInfo is null)
            yield break;

        foreach (var xref in video.ReleaseInfo.CrossReferences)
        {
            if (xref.AnidbAnimeID is > 0 and var animeId && seen.Add(animeId))
                yield return (animeId, null);
        }
    }

    private static string GetRelativeDirectory(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        if (!normalized.StartsWith('/'))
            normalized = "/" + normalized;

        var lastSlash = normalized.LastIndexOf('/');
        return lastSlash <= 0 ? "/" : normalized[..lastSlash];
    }
}
