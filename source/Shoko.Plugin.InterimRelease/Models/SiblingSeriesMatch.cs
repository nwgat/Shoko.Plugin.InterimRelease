using Shoko.Abstractions.Metadata.Anidb;

namespace Shoko.Plugin.InterimRelease.Models;

/// <summary>
/// Result of inferring the parent AniDB series from already-linked sibling
/// files in the same directory.
/// </summary>
/// <param name="AnidbAnimeId">The inferred AniDB anime ID.</param>
/// <param name="LocalAnime">The already-loaded local AniDB anime metadata, if available on a sibling.</param>
/// <param name="SiblingCount">Number of linked sibling files agreeing on this series.</param>
/// <param name="Directory">The relative directory path where the siblings were found.</param>
public sealed record SiblingSeriesMatch(
    int AnidbAnimeId,
    IAnidbAnime? LocalAnime,
    int SiblingCount,
    string Directory
);
