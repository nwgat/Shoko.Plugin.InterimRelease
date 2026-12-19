using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Shoko.Abstractions.Actions;
using Shoko.Abstractions.ScheduledActions;
using Shoko.Abstractions.Video.Services;

namespace Shoko.Plugin.InterimRelease.ScheduledActions;

/// <summary>
/// Scheduled action that scans unrecognized videos and queues release searches
/// so files sitting beside already-linked siblings can receive temporary
/// offline links. Appears dynamically in Shoko Web UI under
/// <b>Settings → Scheduled Actions → Interim Release</b>.
/// </summary>
public class ScanUnrecognizedSiblingsScheduledAction : IScheduledAction
{
    private readonly ILogger<ScanUnrecognizedSiblingsScheduledAction> _logger;

    private readonly IVideoService _videoService;

    private readonly IVideoReleaseService _videoReleaseService;

    /// <inheritdoc/>
    public string Name => "Scan Unrecognized Files (Interim Sibling Match)";

    /// <inheritdoc/>
    public string Description => "Queues release searches for all unrecognized videos so files sitting in folders with already-linked siblings can be matched offline.";

    /// <inheritdoc/>
    public ActionCategory Category => ActionCategory.PluginInferred;

    /// <inheritdoc/>
    public IReadOnlyList<ActionTrigger> DefaultTriggers => [];

    /// <summary>
    /// Initializes a new instance of <see cref="ScanUnrecognizedSiblingsScheduledAction"/>.
    /// </summary>
    public ScanUnrecognizedSiblingsScheduledAction(
        ILogger<ScanUnrecognizedSiblingsScheduledAction> logger,
        IVideoService videoService,
        IVideoReleaseService videoReleaseService
    )
    {
        _logger = logger;
        _videoService = videoService;
        _videoReleaseService = videoReleaseService;
    }

    /// <inheritdoc/>
    public async Task Execute(IProgress<decimal> progress, CancellationToken token)
    {
        var unrecognized = _videoService.GetUnrecognizedVideos();
        _logger.LogInformation("Interim Release: scheduling release searches for {Count} unrecognized video(s).", unrecognized.Count);

        if (unrecognized.Count == 0)
        {
            progress.Report(100);
            return;
        }

        progress.Report(0);
        for (var i = 0; i < unrecognized.Count; i++)
        {
            token.ThrowIfCancellationRequested();

            var video = unrecognized[i];
            if (!video.IsIgnored)
            {
                await _videoReleaseService
                    .ScheduleFindReleaseForVideo(video, force: false, skipEvents: false, relocateFiles: true, prioritize: false)
                    .ConfigureAwait(false);
            }

            progress.Report(100m * (i + 1) / unrecognized.Count);
        }
    }
}
