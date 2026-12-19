// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Hosting;
using PaperMalKing.Startup.Web;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class ApplicationOwnerStartupService(ApplicationOwnerService applicationOwnerService) : BackgroundService
{
	protected override Task ExecuteAsync(CancellationToken stoppingToken)
		=> applicationOwnerService.PopulateAsync(cancellationToken: stoppingToken);
}
