// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.JsonModels;
using NetCord.Rest;
using PaperMalKing.Startup.Web.Guilds;

namespace Tantei.Tests;

public sealed class BotGuildPresenceTests
{
	private const ulong GuildId = 100UL;
	private const ulong MissingGuildId = 999UL;
	private const ulong UserId = 200UL;
	private const ulong AdminRoleId = 300UL;
	private const ulong MemberRoleId = 301UL;
	private const string GuildName = "Tantei Guild";
	private const string IconHash = "a1b2c3";
	private static readonly string TestBotToken = $"{Convert.ToBase64String("123456789012345678"u8)}.test.token";

	[Test]
	public async Task GetGuildReturnsGuildInfoOnCacheHit()
	{
		using var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var gatewayClient = CreateGatewayClient(requestHandler, CreateCachedGuild(IconHash));
		var logger = new RecordingLogger<BotGuildPresence>();
		var presence = new BotGuildPresence(gatewayClient, logger);

		var info = presence.GetGuild(GuildId);

		await Assert.That(info).IsNotNull();
		await Assert.That(info!.GuildId).IsEqualTo(GuildId);
		await Assert.That(info.Name).IsEqualTo(GuildName);
		await Assert.That(info.IconUrl).IsEqualTo($"https://cdn.discordapp.com/icons/{GuildId}/{IconHash}.png");
	}

	[Test]
	public async Task GetGuildReturnsNullOnCacheMiss()
	{
		using var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var gatewayClient = CreateGatewayClient(requestHandler);
		var logger = new RecordingLogger<BotGuildPresence>();
		var presence = new BotGuildPresence(gatewayClient, logger);

		await Assert.That(presence.GetGuild(MissingGuildId)).IsNull();
	}

	[Test]
	public async Task IsGuildAdminAsyncReturnsFalseOnCacheMissWithoutCallingRest()
	{
		using var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var gatewayClient = CreateGatewayClient(requestHandler);
		var logger = new RecordingLogger<BotGuildPresence>();
		var presence = new BotGuildPresence(gatewayClient, logger);

		var isAdmin = await presence.IsGuildAdminAsync(MissingGuildId, UserId);

		await Assert.That(isAdmin).IsFalse();
		await Assert.That(handler.CallCount).IsEqualTo(0);
	}

	[Test]
	[Arguments(AdminRoleId, true)]
	[Arguments(MemberRoleId, false)]
	public async Task IsGuildAdminAsyncEvaluatesManageGuildPermission(ulong roleId, bool expectedIsAdmin)
	{
		var responseJson = $$"""
			{
				"user": { "id": "{{UserId}}", "username": "member", "discriminator": "0001" },
				"roles": ["{{roleId}}"],
				"joined_at": "2024-01-01T00:00:00.000000+00:00"
			}
			""";
		using var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent(responseJson, Encoding.UTF8, "application/json"),
		});
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var gatewayClient = CreateGatewayClient(requestHandler, CreateCachedGuild(iconHash: null));
		var logger = new RecordingLogger<BotGuildPresence>();
		var presence = new BotGuildPresence(gatewayClient, logger);

		var isAdmin = await presence.IsGuildAdminAsync(GuildId, UserId);

		await Assert.That(isAdmin).IsEqualTo(expectedIsAdmin);
		await Assert.That(handler.CallCount).IsEqualTo(1);
		await Assert.That(logger.Entries).IsEmpty();
	}

	[Test]
	public async Task IsGuildAdminAsyncReturnsFalseQuietlyOn404()
	{
		using var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
		{
			Content = new StringContent("{\"message\":\"Unknown Member\",\"code\":10007}", Encoding.UTF8, "application/json"),
		});
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var gatewayClient = CreateGatewayClient(requestHandler, CreateCachedGuild(iconHash: null));
		var logger = new RecordingLogger<BotGuildPresence>();
		var presence = new BotGuildPresence(gatewayClient, logger);

		var isAdmin = await presence.IsGuildAdminAsync(GuildId, UserId);

		await Assert.That(isAdmin).IsFalse();
		await Assert.That(logger.Entries).IsEmpty();
	}

	[Test]
	public async Task IsGuildAdminAsyncLogsErrorAndReturnsFalseOnNon404RestException()
	{
		using var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
		{
			Content = new StringContent("{\"message\":\"Internal Error\",\"code\":0}", Encoding.UTF8, "application/json"),
		});
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var gatewayClient = CreateGatewayClient(requestHandler, CreateCachedGuild(iconHash: null));
		var logger = new RecordingLogger<BotGuildPresence>();
		var presence = new BotGuildPresence(gatewayClient, logger);

		var isAdmin = await presence.IsGuildAdminAsync(GuildId, UserId);

		await Assert.That(isAdmin).IsFalse();
		await Assert.That(logger.Entries.Exists(static e => e.Level == LogLevel.Warning)).IsTrue();
	}

	private static GatewayClient CreateGatewayClient(RestRequestHandler requestHandler, JsonGuild? jsonGuild = null)
	{
		var configuration = new GatewayClientConfiguration
		{
			CacheProvider = new PrePopulatedCacheProvider(jsonGuild),
			RestClientConfiguration = new RestClientConfiguration
			{
				RequestHandler = requestHandler,
			},
		};

		return new(new BotToken(TestBotToken), configuration);
	}

	private static JsonGuild CreateCachedGuild(string? iconHash)
	{
		return new()
		{
			Id = GuildId,
			Name = GuildName,
			IconHash = iconHash,
			OwnerId = 1UL,
			Roles =
			[
				new JsonRole
				{
					Id = GuildId,
					Name = "@everyone",
					Permissions = default,
				},
				new JsonRole
				{
					Id = AdminRoleId,
					Name = "admin",
					Permissions = Permissions.ManageGuild,
				},
				new JsonRole
				{
					Id = MemberRoleId,
					Name = "member",
					Permissions = Permissions.SendMessages,
				},
			],
		};
	}

	private sealed class PrePopulatedCacheProvider(JsonGuild? _jsonGuild) : IGatewayClientCacheProvider
	{
		public IGatewayClientCache Create(ulong clientId, RestClient client)
		{
			IGatewayClientCache cache = ImmutableGatewayClientCacheProvider.Empty.Create(clientId, client);
			if (_jsonGuild is not null)
			{
				cache = cache.CacheGuild(new Guild(_jsonGuild, clientId, client, TestDictionaryProvider.Instance));
			}

			return cache;
		}
	}

	private sealed class TestDictionaryProvider : IDictionaryProvider
	{
		public static readonly TestDictionaryProvider Instance = new();

		public IReadOnlyDictionary<TKey, TElement> CreateDictionary<TSource, TKey, TElement>(
			IEnumerable<TSource> source,
			Func<TSource, TKey> keySelector,
			Func<TSource, TElement> elementSelector)
			where TKey : notnull
			where TElement : class
			=> source.ToDictionary(keySelector, elementSelector);
	}
}
