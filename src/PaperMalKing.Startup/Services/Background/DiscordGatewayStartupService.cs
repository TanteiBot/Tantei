// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.Startup.Services.Background;

public sealed class DiscordGatewayStartupService(
	Func<CancellationToken, Task> startGateway,
	Func<CancellationToken, Task> closeGateway,
	Func<CancellationToken, Task<int>> registerCommands,
	ILogger<DiscordGatewayStartupService> logger,
	TimeProvider? timeProvider = null,
	TimeSpan? initialRetryDelay = null,
	TimeSpan? maxRetryDelay = null) : BackgroundService
{
	public static readonly TimeSpan DefaultInitialRetryDelay = TimeSpan.FromSeconds(5);
	public static readonly TimeSpan DefaultMaxRetryDelay = TimeSpan.FromMinutes(2);

	private readonly Func<CancellationToken, Task> _startGateway = startGateway;
	private readonly Func<CancellationToken, Task> _closeGateway = closeGateway;
	private readonly Func<CancellationToken, Task<int>> _registerCommands = registerCommands;
	private readonly ILogger<DiscordGatewayStartupService> _logger = logger;
	private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
	private readonly TimeSpan _initialRetryDelay = initialRetryDelay ?? DefaultInitialRetryDelay;
	private readonly TimeSpan _maxRetryDelay = maxRetryDelay ?? DefaultMaxRetryDelay;
	private int _gatewayStarted;

	[ActivatorUtilitiesConstructor]
	public DiscordGatewayStartupService(
		GatewayClient gatewayClient,
		IOptions<GatewayClientOptions> gatewayOptions,
		ApplicationCommandService<ApplicationCommandContext> commandService,
		ILogger<DiscordGatewayStartupService> logger,
		TimeProvider? timeProvider = null)
		: this(
			async ct => await gatewayClient.StartAsync(gatewayOptions.Value.Presence, ct),
			async ct => await gatewayClient.CloseAsync(cancellationToken: ct),
			async ct =>
			{
				ApplicationCommandServiceManager manager = new();
				manager.AddService(commandService);
				var commands = await manager.RegisterCommandsAsync(gatewayClient.Rest, gatewayClient.Id, cancellationToken: ct);
				return commands.Count;
			},
			logger,
			timeProvider)
	{
	}

	public override async Task StopAsync(CancellationToken cancellationToken)
	{
		await base.StopAsync(cancellationToken);

		if (Volatile.Read(ref this._gatewayStarted) == 0)
		{
			return;
		}

		try
		{
			await this._closeGateway(cancellationToken);
		}
#pragma warning disable CA1031
		catch (Exception ex)
#pragma warning restore CA1031
		{
			if (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
			{
				this._logger.FailedToCloseDiscordGateway(ex);
			}
		}
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await Task.Yield();

		if (!await this.ConnectGatewayWithRetryAsync(stoppingToken))
		{
			return;
		}

		await this.RegisterCommandsWithRetryAsync(stoppingToken);
	}

	private static TimeSpan NextDelay(TimeSpan current, TimeSpan max)
	{
		var doubledTicks = current.Ticks > max.Ticks / 2 ? max.Ticks : current.Ticks * 2;
		return TimeSpan.FromTicks(Math.Min(doubledTicks, max.Ticks));
	}

	private async Task<bool> ConnectGatewayWithRetryAsync(CancellationToken stoppingToken)
	{
		var delay = this._initialRetryDelay;

		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				await this._startGateway(stoppingToken);
				Volatile.Write(ref this._gatewayStarted, 1);
				this._logger.DiscordGatewayStarted();
				return true;
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return false;
			}
#pragma warning disable CA1031
			catch (Exception ex)
#pragma warning restore CA1031
			{
				this._logger.FailedToStartDiscordGatewayRetrying(ex, delay);
			}

			try
			{
				await Task.Delay(delay, this._timeProvider, stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return false;
			}

			delay = NextDelay(delay, this._maxRetryDelay);
		}

		return false;
	}

	private async Task RegisterCommandsWithRetryAsync(CancellationToken stoppingToken)
	{
		var delay = this._initialRetryDelay;

		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				var count = await this._registerCommands(stoppingToken);
				this._logger.RegisteredApplicationCommands(count);
				return;
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return;
			}
#pragma warning disable CA1031
			catch (Exception ex)
#pragma warning restore CA1031
			{
				this._logger.FailedToRegisterApplicationCommandsRetrying(ex, delay);
			}

			try
			{
				await Task.Delay(delay, this._timeProvider, stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return;
			}

			delay = NextDelay(delay, this._maxRetryDelay);
		}
	}
}
