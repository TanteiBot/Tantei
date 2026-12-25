// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NetCord;
using PaperMalKing.Startup.Options;
using PaperMalKing.Startup.Web.Guilds;
using PaperMalKing.Startup.Web.Tokens;

namespace Tantei.Tests;

public sealed class UserGuildsProviderTests
{
	private const ulong UserId = 42UL;

	private const ulong CachedGuildId = 100UL;

	private const ulong FetchedGuildId = 200UL;

	private const string GuildsPayload = """[{"id":"200","name":"Fetched","icon":null,"permissions":"32"}]""";

	private const string AccessToken = "access";

	private const string RefreshToken = "refresh";

	private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(7);

	private static async Task<(DiscordOAuthTokenStore Store, SqliteConnection Connection)> CreateStoreAsync(TimeProvider timeProvider)
	{
		var (factory, connection, dataProtection) = await SqliteInMemoryDatabase.CreateAsync(addDataProtection: true);
		return (new(factory, dataProtection!, timeProvider, NullLogger<DiscordOAuthTokenStore>.Instance), connection);
	}

	private static DiscordTokenRefreshService CreateTokenRefreshService(DiscordOAuthTokenStore store,
																		TimeProvider timeProvider,
																		FakeHttpMessageHandler? tokenEndpoint = null) =>
		new(store,
			Options.Create(new DiscordOptions { Token = "token", ClientId = "client-id", ClientSecret = "client-secret", Activities = [], }),
			timeProvider,
			NullLogger<DiscordTokenRefreshService>.Instance,
			tokenEndpoint);

	private static UserGuildsProvider CreateProvider(UserGuildsCache cache,
													   DiscordTokenRefreshService tokenRefreshService,
													   HttpMessageHandler handler)
		=> new(cache, tokenRefreshService, new(new FakeHttpMessageHandlerFactory(handler)), NullLogger<UserGuildsProvider>.Instance);

	[Test]
	public async Task ReturnsCachedGuildsWithoutCallingDiscord()
	{
		var timeProvider = new FakeTimeProvider(Start);
		var (store, connection) = await CreateStoreAsync(timeProvider);
		await using var ownedConnection = connection;
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		using var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var cache = new UserGuildsCache(memoryCache);
		cache.Set(UserId, [new(CachedGuildId, "Cached", IconUrl: null, Permissions.ManageGuild),]);

		using var handler = new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK));
		using var tokenRefreshService = CreateTokenRefreshService(store, timeProvider);

		var result = await CreateProvider(cache, tokenRefreshService, handler).GetGuildsAsync(UserId, cancellationToken);

		await Assert.That(result.Status).IsEqualTo(UserGuildsLookupStatus.Found);
		await Assert.That(result.Guilds.Select(g => g.Id)).IsEquivalentTo([CachedGuildId,]);
		await Assert.That(handler.CallCount).IsEqualTo(0);
	}

	[Test]
	public async Task RefetchesFromDiscordWhenTheCacheIsColdButTheTokenIsStillGood()
	{
		var timeProvider = new FakeTimeProvider(Start);
		var (store, connection) = await CreateStoreAsync(timeProvider);
		await using var ownedConnection = connection;
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		store.Save(UserId, AccessToken, RefreshToken, Start + TokenLifetime);

		using var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var cache = new UserGuildsCache(memoryCache);

		using var handler = new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK)
		{
			Content = new StringContent(GuildsPayload, Encoding.UTF8, "application/json"),
		});
		using var tokenRefreshService = CreateTokenRefreshService(store, timeProvider);

		var result = await CreateProvider(cache, tokenRefreshService, handler).GetGuildsAsync(UserId, cancellationToken);

		await Assert.That(result.Status).IsEqualTo(UserGuildsLookupStatus.Found);
		await Assert.That(result.Guilds.Select(g => g.Id)).IsEquivalentTo([FetchedGuildId,]);
		await Assert.That(cache.TryGet(UserId, out _)).IsTrue();
	}

	[Test]
	public async Task ReportsReauthRequiredWhenTheCacheIsColdAndNoTokenIsStored()
	{
		var timeProvider = new FakeTimeProvider(Start);
		var (store, connection) = await CreateStoreAsync(timeProvider);
		await using var ownedConnection = connection;
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		using var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var cache = new UserGuildsCache(memoryCache);
		using var handler = new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK));
		using var tokenRefreshService = CreateTokenRefreshService(store, timeProvider);

		var result = await CreateProvider(cache, tokenRefreshService, handler).GetGuildsAsync(UserId, cancellationToken);

		await Assert.That(result.Status).IsEqualTo(UserGuildsLookupStatus.ReauthRequired);
		await Assert.That(result.Guilds).IsEmpty();
		await Assert.That(handler.CallCount).IsEqualTo(0);
		await Assert.That(cache.TryGet(UserId, out _)).IsFalse();
	}

	[Test]
	public async Task ReportsDiscordUnavailableWhenDiscordCannotBeReached()
	{
		var timeProvider = new FakeTimeProvider(Start);
		var (store, connection) = await CreateStoreAsync(timeProvider);
		await using var ownedConnection = connection;
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		store.Save(UserId, AccessToken, RefreshToken, Start + TokenLifetime);

		using var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var cache = new UserGuildsCache(memoryCache);
		using var handler = new FakeHttpMessageHandler(_ => throw new HttpRequestException("boom"));
		using var tokenRefreshService = CreateTokenRefreshService(store, timeProvider);

		var result = await CreateProvider(cache, tokenRefreshService, handler).GetGuildsAsync(UserId, cancellationToken);

		await Assert.That(result.Status).IsEqualTo(UserGuildsLookupStatus.DiscordUnavailable);
		await Assert.That(result.Guilds).IsEmpty();
		await Assert.That(cache.TryGet(UserId, out _)).IsFalse();
	}

	[Test]
	[Arguments(HttpStatusCode.Unauthorized)]
	[Arguments(HttpStatusCode.InternalServerError)]
	public async Task ReportsDiscordUnavailableWhenDiscordReturnsErrorStatus(HttpStatusCode statusCode)
	{
		var timeProvider = new FakeTimeProvider(Start);
		var (store, connection) = await CreateStoreAsync(timeProvider);
		await using var ownedConnection = connection;
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		store.Save(UserId, AccessToken, RefreshToken, Start + TokenLifetime);

		using var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var cache = new UserGuildsCache(memoryCache);
		using var handler = new FakeHttpMessageHandler(_ => new(statusCode));
		using var tokenRefreshService = CreateTokenRefreshService(store, timeProvider);

		var result = await CreateProvider(cache, tokenRefreshService, handler).GetGuildsAsync(UserId, cancellationToken);

		await Assert.That(result.Status).IsEqualTo(UserGuildsLookupStatus.DiscordUnavailable);
		await Assert.That(result.Guilds).IsEmpty();
		await Assert.That(cache.TryGet(UserId, out _)).IsFalse();
	}

	[Test]
	public async Task ReportsDiscordUnavailableWhenTheTokenRefreshFailsTransiently()
	{
		var timeProvider = new FakeTimeProvider(Start);
		var (store, connection) = await CreateStoreAsync(timeProvider);
		await using var ownedConnection = connection;
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		store.Save(UserId, AccessToken, RefreshToken, Start.AddSeconds(1));

		using var memoryCache = new MemoryCache(new MemoryCacheOptions());
		var cache = new UserGuildsCache(memoryCache);
		using var guildsHandler = new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK)
		{
			Content = new StringContent(GuildsPayload, Encoding.UTF8, "application/json"),
		});
		using var tokenEndpoint = new FakeHttpMessageHandler(_ => new(HttpStatusCode.ServiceUnavailable));
		using var tokenRefreshService = CreateTokenRefreshService(store, timeProvider, tokenEndpoint);

		var result = await CreateProvider(cache, tokenRefreshService, guildsHandler).GetGuildsAsync(UserId, cancellationToken);

		await Assert.That(result.Status).IsEqualTo(UserGuildsLookupStatus.DiscordUnavailable);
		await Assert.That(guildsHandler.CallCount).IsEqualTo(0);
		await Assert.That(store.Get(UserId)).IsNotNull();
	}
}
