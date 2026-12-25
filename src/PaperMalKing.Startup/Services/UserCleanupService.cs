// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetCord.Gateway;
using NetCord.Rest;
using PaperMalKing.Database;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Tokens;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Services;

internal sealed class UserCleanupService(
	ILogger<UserCleanupService> _logger,
	GatewayClient _gatewayClient,
	IDbContextFactory<DatabaseContext> _dbContextFactory,
	GeneralUserService _userService,
	DiscordOAuthTokenStore _tokenStore,
	IOptions<WebOptions> _webOptions,
	TimeProvider _timeProvider)
{
	[SuppressMessage("Roslynator", "RCS1261:Resource can be disposed asynchronously", Justification = "Sqlite does not support async")]
	public async Task ExecuteCleanupAsync()
	{
		using var db = _dbContextFactory.CreateDbContext();
		_logger.StartingUserCleanup();
		foreach (var discordUser in db.DiscordUsers.TagWith("Query users for cleanup").TagWithCallSite().Include(x => x.Guilds).AsNoTracking().ToArray())
		{
			var userId = discordUser.DiscordUserId;
			foreach (var guildId in discordUser.Guilds.Select(x => x.DiscordGuildId))
			{
				if (!_gatewayClient.Cache.Guilds.ContainsKey(guildId))
				{
					continue;
				}

				try
				{
					_ = await _gatewayClient.Rest.GetGuildUserAsync(guildId, userId);
				}
				catch (RestException ex) when (ex.StatusCode is HttpStatusCode.NotFound)
				{
					await _userService.RemoveUserInGuildAsync(guildId, userId);
				}
			}
		}

		var threshold = _timeProvider.GetUtcNow().AddDays(-_webOptions.Value.CookieLifetimeInDays);
		var prunedTokens = _tokenStore.PruneUnusedSince(threshold);
		_logger.PrunedUnusedDiscordTokens(prunedTokens);
		_logger.FinishingUserCleanup();
	}
}
