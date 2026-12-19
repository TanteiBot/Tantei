// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json;
using Microsoft.Extensions.Logging;
using NetCord.Rest;
using PaperMalKing.Startup.Web.Tokens;

namespace PaperMalKing.Startup.Web.Guilds;

public sealed class UserGuildsProvider(UserGuildsCache _userGuildsCache,
									   DiscordTokenRefreshService _tokenRefreshService,
									   DiscordUserGuildsClient _guildsClient,
									   ILogger<UserGuildsProvider> _logger) : IUserGuildsProvider
{
	public async Task<UserGuildsLookupResult> GetGuildsAsync(ulong discordUserId, CancellationToken cancellationToken)
	{
		if (_userGuildsCache.TryGet(discordUserId, out var cached))
		{
			return UserGuildsLookupResult.Found(cached);
		}

		var token = await _tokenRefreshService.GetValidAccessTokenAsync(discordUserId, cancellationToken);
		if (!token.IsValid)
		{
			return token.Status == DiscordAccessTokenStatus.ReauthRequired
				? UserGuildsLookupResult.ReauthRequired
				: UserGuildsLookupResult.DiscordUnavailable;
		}

		try
		{
			var guilds = await _guildsClient.GetGuildsAsync(token.AccessToken, cancellationToken);
			_userGuildsCache.Set(discordUserId, guilds);
			return UserGuildsLookupResult.Found(guilds);
		}
		catch (Exception ex) when ((ex is RestException or RestRateLimitedException or HttpRequestException or TaskCanceledException or JsonException) &&
									!cancellationToken.IsCancellationRequested)
		{
			_logger.FailedToRefetchDiscordGuilds(ex, discordUserId);
			return UserGuildsLookupResult.DiscordUnavailable;
		}
	}
}
