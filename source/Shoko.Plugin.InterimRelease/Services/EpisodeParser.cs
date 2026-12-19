using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shoko.Abstractions.Config;
using Shoko.Abstractions.Metadata.Enums;
using Shoko.Abstractions.Video;
using Shoko.Abstractions.Video.Enums;
using Shoko.Abstractions.Video.Release;
using Shoko.Plugin.InterimRelease.Configuration;
using Shoko.Plugin.InterimRelease.Models;
using Shoko.Plugin.OfflineImporter.Abstractions.Services;

namespace Shoko.Plugin.InterimRelease.Services;

/// <summary>
/// Parses episode numbers and release metadata from video file paths using
/// <see cref="IOfflineMatchingService"/> when Offline Importer is installed,
/// falling back to built-in regex patterns otherwise.
/// </summary>
public partial class EpisodeParser
{
    private readonly ILogger<EpisodeParser> _logger;

    private readonly IServiceProvider _serviceProvider;

    private readonly ConfigurationProvider<InterimReleaseConfiguration> _configurationProvider;

    /// <summary>
    /// Initializes a new instance of <see cref="EpisodeParser"/>.
    /// </summary>
    public EpisodeParser(
        ILogger<EpisodeParser> logger,
        IServiceProvider serviceProvider,
        ConfigurationProvider<InterimReleaseConfiguration> configurationProvider
    )
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _configurationProvider = configurationProvider;
    }

    /// <summary>
    /// Parses episode information from a video file location.
    /// </summary>
    /// <param name="videoFile">The video file to parse.</param>
    /// <returns>The parsed episode info, or <c>null</c> if none could be extracted.</returns>
    public ParsedEpisodeMatch? Parse(IVideoFile videoFile)
    {
        var config = _configurationProvider.Load();

        if (config.UseOfflineImporterParser)
        {
            var offlineMatch = TryParseWithOfflineImporter(videoFile);
            if (offlineMatch is not null)
                return offlineMatch;
        }

        return ParseWithFallbackRegex(videoFile.FileName);
    }

    /// <summary>
    /// Resolves a parsed release group name to a <see cref="ReleaseGroup"/>,
    /// using <see cref="IOfflineReleaseGroupService"/> when available.
    /// </summary>
    /// <param name="groupName">The raw release group name.</param>
    /// <returns>The resolved release group, or <c>null</c> if <paramref name="groupName"/> is empty.</returns>
    public ReleaseGroup? ResolveReleaseGroup(string? groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
            return null;

        var trimmed = groupName.Trim();
        var config = _configurationProvider.Load();
        if (config.MapReleaseGroupViaOfflineImporter)
        {
            var groupService = _serviceProvider.GetService<IOfflineReleaseGroupService>();
            if (groupService is not null)
            {
                var mapped = groupService.GetReleaseGroupByName(trimmed);
                if (mapped is not null)
                    return mapped;
            }
        }

        return new ReleaseGroup
        {
            ID = trimmed,
            Name = trimmed,
            ShortName = trimmed,
            Source = "Interim",
        };
    }

    private ParsedEpisodeMatch? TryParseWithOfflineImporter(IVideoFile videoFile)
    {
        var matcher = _serviceProvider.GetService<IOfflineMatchingService>();
        if (matcher is null)
            return null;

        var parsed = videoFile.IsAvailable
            ? matcher.Match(videoFile.ManagedFolder, videoFile.RelativePath)
            : matcher.Match(videoFile.FileName);

        if (!parsed.Success || parsed.EpisodeStart <= 0 || parsed.EpisodeEnd <= 0)
        {
            _logger.LogInformation(
                "OfflineImporter matcher did not extract an episode range for {FileName}. Falling back to regex.",
                videoFile.FileName
            );
            return null;
        }

        var start = (int)Math.Floor(parsed.EpisodeStart);
        var end = (int)Math.Floor(parsed.EpisodeEnd);
        if (start <= 0 || end < start)
            return null;

        return new ParsedEpisodeMatch
        {
            Source = $"OfflineImporter:{parsed.RuleName}",
            EpisodeType = parsed.EpisodeType,
            EpisodeStart = start,
            EpisodeEnd = end,
            ReleaseGroup = parsed.ReleaseGroup,
            ReleaseSource = parsed.ReleaseSource,
            ReleaseVersion = parsed.ReleaseVersion,
            IsCreditless = parsed.IsCreditless,
            IsCensored = parsed.IsCensored,
        };
    }

    private static ParsedEpisodeMatch? ParseWithFallbackRegex(string fileName)
    {
        var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrWhiteSpace(nameWithoutExt))
            return null;

        string? releaseGroup = null;
        var groupMatch = ReleaseGroupRegex().Match(nameWithoutExt);
        if (groupMatch.Success)
            releaseGroup = groupMatch.Groups["group"].Value;

        var seasonEpisode = SeasonEpisodeRegex().Match(nameWithoutExt);
        if (seasonEpisode.Success && TryParseRange(seasonEpisode, out var seStart, out var seEnd, out var seVersion))
        {
            return new ParsedEpisodeMatch
            {
                Source = "Fallback:SeasonEpisode",
                EpisodeType = EpisodeType.Episode,
                EpisodeStart = seStart,
                EpisodeEnd = seEnd,
                ReleaseGroup = releaseGroup,
                ReleaseVersion = seVersion,
                ReleaseSource = GuessReleaseSource(nameWithoutExt),
            };
        }

        var specialMatch = SpecialRegex().Match(nameWithoutExt);
        if (specialMatch.Success && TryParseRange(specialMatch, out var spStart, out var spEnd, out var spVersion))
        {
            return new ParsedEpisodeMatch
            {
                Source = "Fallback:Special",
                EpisodeType = EpisodeType.Special,
                EpisodeStart = spStart,
                EpisodeEnd = spEnd,
                ReleaseGroup = releaseGroup,
                ReleaseVersion = spVersion,
                ReleaseSource = GuessReleaseSource(nameWithoutExt),
            };
        }

        var dashEpisode = DashEpisodeRegex().Match(nameWithoutExt);
        if (dashEpisode.Success && TryParseRange(dashEpisode, out var epStart, out var epEnd, out var epVersion))
        {
            return new ParsedEpisodeMatch
            {
                Source = "Fallback:DashEpisode",
                EpisodeType = EpisodeType.Episode,
                EpisodeStart = epStart,
                EpisodeEnd = epEnd,
                ReleaseGroup = releaseGroup,
                ReleaseVersion = epVersion,
                ReleaseSource = GuessReleaseSource(nameWithoutExt),
            };
        }

        return null;
    }

    private static bool TryParseRange(Match match, out int start, out int end, out int? version)
    {
        start = 0;
        end = 0;
        version = null;

        if (!int.TryParse(match.Groups["start"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out start) || start <= 0)
            return false;

        if (match.Groups["end"].Success)
        {
            if (!int.TryParse(match.Groups["end"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out end) || end < start)
                end = start;
        }
        else
        {
            end = start;
        }

        if (match.Groups["ver"].Success && int.TryParse(match.Groups["ver"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedVer) && parsedVer > 0)
            version = parsedVer;

        return true;
    }

    private static ReleaseSource? GuessReleaseSource(string name)
    {
        if (name.Contains("WEB", StringComparison.OrdinalIgnoreCase))
            return ReleaseSource.Web;
        if (name.Contains("BluRay", StringComparison.OrdinalIgnoreCase) || name.Contains("BD", StringComparison.OrdinalIgnoreCase))
            return ReleaseSource.BluRay;
        if (name.Contains("DVD", StringComparison.OrdinalIgnoreCase))
            return ReleaseSource.DVD;
        if (name.Contains("HDTV", StringComparison.OrdinalIgnoreCase))
            return ReleaseSource.TV;

        return null;
    }

    [GeneratedRegex(@"^\s*\[(?<group>[^\]]+)\]", RegexOptions.Compiled)]
    private static partial Regex ReleaseGroupRegex();

    [GeneratedRegex(@"\bS\d{1,2}E(?<start>\d{1,4})(?:\s*[-~]\s*E?(?<end>\d{1,4}))?(?:v(?<ver>\d+))?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SeasonEpisodeRegex();

    [GeneratedRegex(@"(?:^|[\s._\-\[\(])(?:SP|Special|OVA|OAD)\s*(?<start>\d{1,3})(?:\s*[-~]\s*(?<end>\d{1,3}))?(?:v(?<ver>\d+))?(?=$|[\s._\-\]\)])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SpecialRegex();

    [GeneratedRegex(@"\s-\s(?<start>\d{1,4})(?:\s*[-~]\s*(?<end>\d{1,4}))?(?:v(?<ver>\d+))?(?=$|[\s._\-\[\(])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DashEpisodeRegex();
}
