// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using System.Text.Json;
using NetCord;
using NetCord.Rest;
using NetCord.Rest.RateLimits;

namespace PaperMalKing.Startup.Web.Guilds;

public sealed class DiscordUserGuildsClient(IHttpMessageHandlerFactory _handlerFactory)
{
	public const string HttpClientName = "DiscordUserGuilds";

	private static readonly RateLimitManagerConfiguration RateLimitConfiguration = new()
	{
		CacheSize = 16,
		CacheCleanupCount = 8,
	};

	public static bool IsTransientDiscordError(Exception exception, CancellationToken cancellationToken = default)
		=> !cancellationToken.IsCancellationRequested
			&& exception is RestException or RestRateLimitedException or HttpRequestException or TaskCanceledException or JsonException;

	public async Task<IReadOnlyList<DiscordPartialGuild>> GetGuildsAsync(string accessToken, CancellationToken cancellationToken)
	{
		var handler = _handlerFactory.CreateHandler(HttpClientName);
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var client = new RestClient(new BearerToken(accessToken), new()
		{
			RequestHandler = requestHandler,
			RateLimitManager = new RateLimitManager(RateLimitConfiguration),
		});

		var guilds = new List<DiscordPartialGuild>();
		await foreach (var guild in client.GetCurrentUserGuildsAsync().WithCancellation(cancellationToken))
		{
			guilds.Add(Map(guild));
		}

		return guilds;
	}

	private static DiscordPartialGuild Map(RestGuild guild)
		=> new(guild.Id, guild.Name, guild.GetIconUrl()?.ToString(format: null, CultureInfo.InvariantCulture), guild.Permissions ?? default);
}
