// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Services;

internal sealed class OnStartupActionsExecutingService(IServiceScopeFactory _serviceScopeFactory) : IHostedLifecycleService
{
	public async Task StartingAsync(CancellationToken cancellationToken)
	{
		using var scope = _serviceScopeFactory.CreateScope();

		foreach (var service in scope.ServiceProvider.GetServices<IExecuteOnStartupService>())
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return;
			}

			await service.ExecuteAsync(cancellationToken);
		}
	}

	public Task StartAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task StartedAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task StoppingAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task StopAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task StoppedAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}
}