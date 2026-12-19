using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Shoko.Abstractions.Config;

namespace Shoko.Plugin.InterimRelease.Configuration;

/// <summary>
/// Configuration for the Interim Release plugin.
/// </summary>
public class InterimReleaseConfiguration : IPluginConfiguration, IReleaseInfoProviderConfiguration
{
    /// <summary>
    /// Enable automatic matching of unrecognized files during release searches.
    /// </summary>
    [Display(Name = "Enable Automatic Matching", Description = "Allow the Interim Release provider to create temporary sibling-based links during automatic release searches.")]
    [DefaultValue(true)]
    public bool EnableAutoMatch { get; set; } = true;

    /// <summary>
    /// Use <c>Shoko.Plugin.OfflineImporter</c> parsing rules when the Offline
    /// Importer plugin is installed and enabled.
    /// </summary>
    [Display(Name = "Use Offline Importer Parser", Description = "Reuse parsing rules from Shoko.Plugin.OfflineImporter when installed. Falls back to built-in regex parsing otherwise.")]
    [DefaultValue(true)]
    public bool UseOfflineImporterParser { get; set; } = true;

    /// <summary>
    /// Attempt to map parsed release group names to AniDB release groups using
    /// <c>Shoko.Plugin.OfflineImporter</c> when available.
    /// </summary>
    [Display(Name = "Map Release Groups via Offline Importer", Description = "Look up parsed release group names in the Offline Importer's local group list when available.")]
    [DefaultValue(true)]
    public bool MapReleaseGroupViaOfflineImporter { get; set; } = true;

    /// <summary>
    /// Check the immediate parent directory when no linked sibling files exist
    /// in the file's own folder (useful for Season / Specials subfolders).
    /// </summary>
    [Display(Name = "Fallback to Parent Folder", Description = "If no linked siblings are found in the same directory, also inspect the immediate parent directory.")]
    [DefaultValue(false)]
    public bool CheckParentFolderFallback { get; set; }

    /// <summary>
    /// Minimum number of linked sibling files in the directory required to
    /// infer the parent AniDB anime ID.
    /// </summary>
    [Display(Name = "Minimum Linked Siblings", Description = "Minimum number of already-linked files in the same folder agreeing on an AniDB series ID before creating a temporary link.")]
    [Range(1, 50)]
    [DefaultValue(1)]
    public int MinimumSiblingCount { get; set; } = 1;

    /// <summary>
    /// Require all linked sibling files in the folder to belong to a single
    /// AniDB anime ID. Prevents linking files inside shared/flat folders.
    /// </summary>
    [Display(Name = "Require Single Series in Folder", Description = "Only infer a series when all linked siblings in the directory belong to the same AniDB anime ID.")]
    [DefaultValue(true)]
    public bool RequireUnambiguousSeries { get; set; } = true;

    /// <summary>
    /// Include the video's ED2K hash on the generated temporary release info.
    /// </summary>
    [Display(Name = "Store Existing ED2K Hash", Description = "Include the file's local ED2K hash digest in the temporary release info.")]
    [DefaultValue(true)]
    public bool StoreExistingHashes { get; set; } = true;

    /// <summary>
    /// Refresh the anime's metadata from AniDB when the parsed episode number
    /// is missing from Shoko's local cache (useful when new episodes aired and
    /// exist on AniDB, even if the file's ED2K hash is not yet known).
    /// </summary>
    [Display(Name = "Refresh Anime Metadata If Episode Missing", Description = "When a parsed episode is not found locally, refresh the AniDB anime metadata once (with cooldown) in case new episode entries were added. Respects AniDB HTTP bans.")]
    [DefaultValue(true)]
    public bool RefreshAnimeMetadataIfEpisodeMissing { get; set; } = true;

    /// <summary>
    /// Minimum delay in hours before Shoko's missing-release scanner re-checks
    /// a temporarily linked file against higher-priority providers (e.g. AniDB).
    /// </summary>
    [Display(Name = "Rescan Delay (Hours)", Description = "How long to wait (in hours) before Shoko re-checks a temporary interim link against AniDB by hash. Set to 0 to disable automatic rescans.")]
    [Range(0, 720)]
    [DefaultValue(12)]
    public int RescanDelayHours { get; set; } = 12;

    /// <summary>
    /// Maximum number of rescan attempts before stopping automatic re-checks.
    /// Set to <c>0</c> for unlimited re-checks.
    /// </summary>
    [Display(Name = "Maximum Rescan Attempts", Description = "Maximum number of automatic rescan attempts for a temporary link. Set to 0 for unlimited attempts.")]
    [Range(0, 1000)]
    [DefaultValue(0)]
    public int MaxRescanAttempts { get; set; }
}
