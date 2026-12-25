// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Hosting;
using PaperMalKing.Startup.Web;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class ApplicationOwnerStartupService(
	ApplicationOwnerService applicationOwnerService,
	GatewayLifecycleHandler lifecycleHandler) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await applicationOwnerService.PopulateAsync(cancellationToken: stoppingToken);
		if (applicationOwnerService.OwnerIds.Count > 0)
		{
			return;
		}

		await lifecycleHandler.WaitForInitialReadyAsync(stoppingToken);
		if (applicationOwnerService.OwnerIds.Count == 0)
		{
			await applicationOwnerService.PopulateAsync(cancellationToken: stoppingToken);
		}
	}
}
