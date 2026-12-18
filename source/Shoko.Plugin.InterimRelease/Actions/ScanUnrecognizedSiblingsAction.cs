using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Shoko.Abstractions.Actions;
using Shoko.Abstractions.Video.Services;

namespace Shoko.Plugin.InterimRelease.Actions;

/// <summary>
/// Executable action that scans unrecognized videos and queues release searches
/// so files sitting beside already-linked siblings can receive temporary
/// offline links immediately.
/// </summary>
public class ScanUnrecognizedSiblingsAction : IExecutableAction
{
    private readonly ILogger<ScanUnrecognizedSiblingsAction> _logger;

    private readonly IVideoService _videoService;

    private readonly IVideoReleaseService _videoReleaseService;

    /// <inheritdoc/>
    public string Name => "Scan Unrecognized Files (Interim Sibling Match)";

    /// <inheritdoc/>
    public string Description => "Queues release searches for all unrecognized videos so files sitting in folders with already-linked siblings can be matched offline.";

    /// <inheritdoc/>
    public ActionCategory Category => ActionCategory.Import;

    /// <inheritdoc/>
    public ActionPermission Permission => ActionPermission.Admin;

    /// <summary>
    /// Initializes a new instance of <see cref="ScanUnrecognizedSiblingsAction"/>.
    /// </summary>
    public ScanUnrecognizedSiblingsAction(
        ILogger<ScanUnrecognizedSiblingsAction> logger,
        IVideoService videoService,
        IVideoReleaseService videoReleaseService
    )
    {
        _logger = logger;
        _videoService = videoService;
        _videoReleaseService = videoReleaseService;
    }

    /// <inheritdoc/>
    public async Task Execute(CancellationToken token = default)
    {
        var unrecognized = _videoService.GetUnrecognizedVideos();
        _logger.LogInformation("Interim Release: scheduling release searches for {Count} unrecognized video(s).", unrecognized.Count);

        foreach (var video in unrecognized)
        {
            token.ThrowIfCancellationRequested();

            if (video.IsIgnored)
                continue;

            await _videoReleaseService
                .ScheduleFindReleaseForVideo(video, force: false, skipEvents: false, relocateFiles: true, prioritize: false)
                .ConfigureAwait(false);
        }
    }
}
