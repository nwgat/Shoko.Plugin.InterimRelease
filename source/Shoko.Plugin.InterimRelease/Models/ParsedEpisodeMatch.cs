using Shoko.Abstractions.Metadata.Enums;
using Shoko.Abstractions.Video.Enums;

namespace Shoko.Plugin.InterimRelease.Models;

/// <summary>
/// Normalized episode parsing result produced either by
/// <c>Shoko.Plugin.OfflineImporter.Abstractions</c> or the built-in regex
/// fallback.
/// </summary>
public sealed class ParsedEpisodeMatch
{
    /// <summary>
    /// Name of the parser or rule that produced this match.
    /// </summary>
    public required string Source { get; init; }

    /// <summary>
    /// Episode type (regular episode, special, credits, trailer, etc.).
    /// </summary>
    public required EpisodeType EpisodeType { get; init; }

    /// <summary>
    /// First episode number covered by the file.
    /// </summary>
    public required int EpisodeStart { get; init; }

    /// <summary>
    /// Last episode number covered by the file.
    /// </summary>
    public required int EpisodeEnd { get; init; }

    /// <summary>
    /// Release group name parsed from the file name, if present.
    /// </summary>
    public string? ReleaseGroup { get; init; }

    /// <summary>
    /// Release source parsed from the file name, if available.
    /// </summary>
    public ReleaseSource? ReleaseSource { get; init; }

    /// <summary>
    /// Release version/revision number (e.g. v2), if present.
    /// </summary>
    public int? ReleaseVersion { get; init; }

    /// <summary>
    /// Whether the file name indicates a creditless OP/ED release.
    /// </summary>
    public bool? IsCreditless { get; init; }

    /// <summary>
    /// Whether the file name indicates censored/uncensored status.
    /// </summary>
    public bool? IsCensored { get; init; }
}
