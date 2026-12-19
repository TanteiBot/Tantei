// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class GatewayLifecycleHandler(ILogger<GatewayLifecycleHandler> logger)
	: IReadyGatewayHandler, IResumeGatewayHandler, IDisconnectGatewayHandler
{
	private readonly TaskCompletionSource _initialReadyTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

	public Task WaitForInitialReadyAsync(CancellationToken cancellationToken = default)
	{
		return this._initialReadyTcs.Task.WaitAsync(cancellationToken);
	}

	public ValueTask HandleAsync(ReadyEventArgs arg)
	{
		logger.DiscordClientReady();
		this._initialReadyTcs.TrySetResult();
		return ValueTask.CompletedTask;
	}

	public ValueTask HandleAsync()
	{
		logger.DiscordClientResumed();
		return ValueTask.CompletedTask;
	}

	public ValueTask HandleAsync(DisconnectEventArgs arg)
	{
		logger.DiscordClientDisconnected(arg.CloseStatus, arg.CloseStatusDescription, arg.Reconnect);
		return ValueTask.CompletedTask;
	}
}
