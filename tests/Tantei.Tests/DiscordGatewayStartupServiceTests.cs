// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.Startup.Services.Background;

namespace Tantei.Tests;

public sealed class DiscordGatewayStartupServiceTests
{
	private const int ExpectedCommandCount = 4;
	private const int TwoAttempts = 2;
	private const int ThreeAttempts = 3;
	private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

	[Test]
	public async Task StartAsyncReturnsWithoutThrowingWhenGatewayThrowsSynchronously()
	{
		using var timeProvider = new TrackingFakeTimeProvider();
		var logger = new RecordingLogger<DiscordGatewayStartupService>();

		using var service = new DiscordGatewayStartupService(
			_ => throw new HttpRequestException("Name or service not known (gateway.discord.gg:443)"),
			_ => Task.CompletedTask,
			_ => Task.FromResult(0),
			logger,
			timeProvider,
			initialRetryDelay: TimeSpan.FromSeconds(5),
			maxRetryDelay: TimeSpan.FromSeconds(20));

		await service.StartAsync(CancellationToken.None);
		await timeProvider.WaitForTimerAsync(TestTimeout);
		await service.StopAsync(CancellationToken.None);

		await Assert.That(logger.Entries).Count().IsGreaterThanOrEqualTo(1);
	}

	[Test]
	public async Task RetriesGatewayWithExponentialBackoffThenRegistersCommandsAndClosesOnStop()
	{
		using var timeProvider = new TrackingFakeTimeProvider();
		var logger = new RecordingLogger<DiscordGatewayStartupService>();
		var gatewayAttempts = 0;
		var commandAttempts = 0;
		var closeCalls = 0;
		var commandsRegistered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		using var service = new DiscordGatewayStartupService(
			_ =>
			{
				gatewayAttempts++;
				if (gatewayAttempts < ThreeAttempts)
				{
					throw new HttpRequestException("offline");
				}

				return Task.CompletedTask;
			},
			_ =>
			{
				closeCalls++;
				return Task.CompletedTask;
			},
			_ =>
			{
				commandAttempts++;
				commandsRegistered.TrySetResult();
				return Task.FromResult(ExpectedCommandCount);
			},
			logger,
			timeProvider,
			initialRetryDelay: TimeSpan.FromSeconds(5),
			maxRetryDelay: TimeSpan.FromSeconds(20));

		await service.StartAsync(CancellationToken.None);
		await timeProvider.WaitForTimerAsync(TestTimeout);
		await Assert.That(gatewayAttempts).IsEqualTo(1);
		await Assert.That(commandAttempts).IsEqualTo(0);

		timeProvider.Advance(TimeSpan.FromSeconds(5));
		await timeProvider.WaitForTimerAsync(TestTimeout);
		await Assert.That(gatewayAttempts).IsEqualTo(TwoAttempts);

		timeProvider.Advance(TimeSpan.FromSeconds(5));
		await Task.Yield();
		await Assert.That(gatewayAttempts).IsEqualTo(TwoAttempts);

		timeProvider.Advance(TimeSpan.FromSeconds(5));
		await commandsRegistered.Task.WaitAsync(TestTimeout, TimeProvider.System);

		await service.StopAsync(CancellationToken.None);

		await Assert.That(gatewayAttempts).IsEqualTo(ThreeAttempts);
		await Assert.That(commandAttempts).IsEqualTo(1);
		await Assert.That(closeCalls).IsEqualTo(1);
	}

	[Test]
	public async Task RetriesCommandRegistrationWhenRestFails()
	{
		using var timeProvider = new TrackingFakeTimeProvider();
		var logger = new RecordingLogger<DiscordGatewayStartupService>();
		var commandAttempts = 0;
		var commandSucceeded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		using var service = new DiscordGatewayStartupService(
			_ => Task.CompletedTask,
			_ => Task.CompletedTask,
			_ =>
			{
				commandAttempts++;
				if (commandAttempts == 1)
				{
					throw new HttpRequestException("rest unreachable");
				}

				commandSucceeded.TrySetResult();
				return Task.FromResult(ExpectedCommandCount);
			},
			logger,
			timeProvider,
			initialRetryDelay: TimeSpan.FromSeconds(5),
			maxRetryDelay: TimeSpan.FromSeconds(20));

		await service.StartAsync(CancellationToken.None);
		await timeProvider.WaitForTimerAsync(TestTimeout);
		await Assert.That(commandAttempts).IsEqualTo(1);

		timeProvider.Advance(TimeSpan.FromSeconds(5));
		await commandSucceeded.Task.WaitAsync(TestTimeout, TimeProvider.System);

		await service.StopAsync(CancellationToken.None);

		await Assert.That(commandAttempts).IsEqualTo(TwoAttempts);
	}

	[Test]
	public async Task StopAsyncDoesNotCloseGatewayWhenConnectionNeverSucceeded()
	{
		using var timeProvider = new TrackingFakeTimeProvider();
		var logger = new RecordingLogger<DiscordGatewayStartupService>();
		var closeCalls = 0;

		using var service = new DiscordGatewayStartupService(
			_ => throw new HttpRequestException("offline"),
			_ =>
			{
				closeCalls++;
				return Task.CompletedTask;
			},
			_ => Task.FromResult(0),
			logger,
			timeProvider,
			initialRetryDelay: TimeSpan.FromSeconds(5),
			maxRetryDelay: TimeSpan.FromSeconds(20));

		await service.StartAsync(CancellationToken.None);
		await timeProvider.WaitForTimerAsync(TestTimeout);
		await service.StopAsync(CancellationToken.None);

		await Assert.That(closeCalls).IsEqualTo(0);
	}

	private sealed class TrackingFakeTimeProvider : FakeTimeProvider, IDisposable
	{
		private readonly SemaphoreSlim _timerCreated = new(0);

		public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
		{
			var timer = base.CreateTimer(callback, state, dueTime, period);
			this._timerCreated.Release();
			return timer;
		}

		public async Task WaitForTimerAsync(TimeSpan timeout)
		{
			if (!await this._timerCreated.WaitAsync(timeout))
			{
				throw new TimeoutException("Timed out waiting for retry timer.");
			}
		}

		public void Dispose()
		{
			this._timerCreated.Dispose();
		}
	}
}
