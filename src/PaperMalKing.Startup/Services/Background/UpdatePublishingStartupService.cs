// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class UpdatePublishingStartupService(
	UpdatePublishingService updatePublishingService,
	GuildCacheReadinessCoordinator readinessCoordinator,
	ILogger<UpdatePublishingStartupService> logger) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		try
		{
			await readinessCoordinator.WaitForReadinessAsync(stoppingToken);
			await updatePublishingService.InitializeAsync(stoppingToken);
		}
#pragma warning disable CA1031
		catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
		{
			logger.LoadingChannelsToPostFailed(ex);
		}
	}
}
