// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

namespace PaperMalKing.Startup.Services.Background;

public sealed class GuildCacheReadinessCoordinator(TimeProvider? timeProvider = null)
	: IReadyGatewayHandler, IGuildCreateGatewayHandler, IGuildDeleteGatewayHandler, IDisposable
{
	public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

	private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
	private readonly Lock _gate = new();
	private readonly TaskCompletionSource _readyTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private HashSet<ulong>? _pendingGuildIds;
	private ITimer? _timeoutTimer;
	private bool _initialReadyReceived;
	private bool _completed;

	public Task WaitForReadinessAsync(CancellationToken cancellationToken = default)
	{
		return this._readyTcs.Task.WaitAsync(cancellationToken);
	}

	public ValueTask HandleAsync(ReadyEventArgs arg)
	{
		bool completeNow = false;

		lock (this._gate)
		{
			if (this._initialReadyReceived)
			{
				return ValueTask.CompletedTask;
			}

			this._initialReadyReceived = true;
			var pending = new HashSet<ulong>(arg.GuildIds);
			if (pending.Count == 0)
			{
				this._completed = true;
				completeNow = true;
			}
			else
			{
				this._pendingGuildIds = pending;
				this._timeoutTimer = this._timeProvider.CreateTimer(
					static state => ((GuildCacheReadinessCoordinator)state!).CompleteFromTimeout(),
					this,
					DefaultTimeout,
					Timeout.InfiniteTimeSpan);
			}
		}

		if (completeNow)
		{
			this._readyTcs.TrySetResult();
		}

		return ValueTask.CompletedTask;
	}

	public ValueTask HandleAsync(GuildCreateEventArgs arg)
	{
		this.MarkGuildResolved(arg.GuildId);
		return ValueTask.CompletedTask;
	}

	public ValueTask HandleAsync(GuildDeleteEventArgs arg)
	{
		this.MarkGuildResolved(arg.GuildId);
		return ValueTask.CompletedTask;
	}

	public void Dispose()
	{
		ITimer? timer;
		lock (this._gate)
		{
			timer = this._timeoutTimer;
			this._timeoutTimer = null;
		}

		timer?.Dispose();
	}

	private void MarkGuildResolved(ulong guildId)
	{
		ITimer? timerToDispose = null;
		bool completeNow = false;

		lock (this._gate)
		{
			if (this._completed || this._pendingGuildIds is null)
			{
				return;
			}

			this._pendingGuildIds.Remove(guildId);
			if (this._pendingGuildIds.Count == 0)
			{
				this._completed = true;
				this._pendingGuildIds = null;
				timerToDispose = this._timeoutTimer;
				this._timeoutTimer = null;
				completeNow = true;
			}
		}

		timerToDispose?.Dispose();

		if (completeNow)
		{
			this._readyTcs.TrySetResult();
		}
	}

	private void CompleteFromTimeout()
	{
		ITimer? timerToDispose;

		lock (this._gate)
		{
			if (this._completed)
			{
				return;
			}

			this._completed = true;
			this._pendingGuildIds = null;
			timerToDispose = this._timeoutTimer;
			this._timeoutTimer = null;
		}

		timerToDispose?.Dispose();
		this._readyTcs.TrySetResult();
	}
}
