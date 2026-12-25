// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Gateway;
using NetCord.Gateway.JsonModels.EventArgs;
using NetCord.JsonModels;
using PaperMalKing.Startup.Services.Background;

namespace Tantei.Tests;

public sealed class GuildCacheReadinessCoordinatorTests
{
	private const ulong BotUserId = 100UL;
	private const ulong GuildOne = 1UL;
	private const ulong GuildTwo = 2UL;
	private const ulong GuildThree = 3UL;
	private const ulong GuildFour = 4UL;
	private const ulong GuildFive = 5UL;
	private const ulong GuildTen = 10UL;
	private const ulong GuildTwenty = 20UL;

	[Test]
	public async Task CompletesImmediatelyWhenReadyHasZeroGuilds()
	{
		using var coordinator = new GuildCacheReadinessCoordinator(new FakeTimeProvider());

		await coordinator.HandleAsync(CreateReady());

		await Assert.That(coordinator.WaitForReadinessAsync().IsCompletedSuccessfully).IsTrue();
	}

	[Test]
	public async Task CompletesOnceAllPendingGuildsAreResolvedByCreateOrDelete()
	{
		using var coordinator = new GuildCacheReadinessCoordinator(new FakeTimeProvider());

		await coordinator.HandleAsync(CreateReady(GuildOne, GuildTwo, GuildThree));
		var waitTask = coordinator.WaitForReadinessAsync();
		await Assert.That(waitTask.IsCompleted).IsFalse();

		await coordinator.HandleAsync(new GuildCreateEventArgs(GuildOne, guild: null));
		await Assert.That(waitTask.IsCompleted).IsFalse();

		await coordinator.HandleAsync(new GuildDeleteEventArgs(new JsonGuild { Id = GuildTwo, IsUnavailable = true }));
		await Assert.That(waitTask.IsCompleted).IsFalse();

		await coordinator.HandleAsync(new GuildCreateEventArgs(GuildThree, guild: null));
		await waitTask;
		await Assert.That(waitTask.IsCompletedSuccessfully).IsTrue();
	}

	[Test]
	public async Task CompletesAfterBoundedTimeoutUsingTimeProvider()
	{
		var timeProvider = new FakeTimeProvider();
		using var coordinator = new GuildCacheReadinessCoordinator(timeProvider);

		await coordinator.HandleAsync(CreateReady(GuildTen, GuildTwenty));
		var waitTask = coordinator.WaitForReadinessAsync();

		timeProvider.Advance(TimeSpan.FromSeconds(29));
		await Assert.That(waitTask.IsCompleted).IsFalse();

		timeProvider.Advance(TimeSpan.FromSeconds(1));
		await waitTask;
		await Assert.That(waitTask.IsCompletedSuccessfully).IsTrue();
	}

	[Test]
	public async Task SubsequentReadyEventsAreIdempotent()
	{
		var timeProvider = new FakeTimeProvider();
		using var coordinator = new GuildCacheReadinessCoordinator(timeProvider);

		await coordinator.HandleAsync(CreateReady(GuildOne));
		var waitTask = coordinator.WaitForReadinessAsync();
		await coordinator.HandleAsync(CreateReady(GuildTwo, GuildThree));
		await Assert.That(waitTask.IsCompleted).IsFalse();

		await coordinator.HandleAsync(new GuildCreateEventArgs(GuildOne, guild: null));
		await waitTask;

		await coordinator.HandleAsync(CreateReady(GuildFour, GuildFive));
		await Assert.That(coordinator.WaitForReadinessAsync().IsCompletedSuccessfully).IsTrue();
	}

	private static ReadyEventArgs CreateReady(params ulong[] guildIds)
	{
		var model = new JsonReadyEventArgs
		{
			User = new JsonUser { Id = BotUserId, Username = "tantei" },
			Guilds = [.. guildIds.Select(id => new JsonEntity { Id = id })],
			SessionId = "session",
		};
		return new ReadyEventArgs(model, null!);
	}
}
