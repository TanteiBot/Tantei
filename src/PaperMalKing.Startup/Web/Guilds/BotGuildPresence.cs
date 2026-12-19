// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using System.Net;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

namespace PaperMalKing.Startup.Web.Guilds;

public sealed class BotGuildPresence(GatewayClient _gatewayClient, ILogger<BotGuildPresence> _logger) : IBotGuildPresence
{
	public BotGuildInfo? GetGuild(ulong guildId)
		=> _gatewayClient.Cache.Guilds.TryGetValue(guildId, out var guild)
			? new(guild.Id, guild.Name, guild.GetIconUrl()?.ToString(format: null, CultureInfo.InvariantCulture))
			: null;

	public async Task<bool> IsGuildAdminAsync(ulong guildId, ulong discordUserId)
	{
		if (!_gatewayClient.Cache.Guilds.TryGetValue(guildId, out var guild))
		{
			return false;
		}

		try
		{
			var member = await _gatewayClient.Rest.GetGuildUserAsync(guildId, discordUserId);
			return member.GetPermissions(guild).HasFlag(Permissions.ManageGuild);
		}
		catch (RestException ex) when (ex.StatusCode is HttpStatusCode.NotFound)
		{
			return false;
		}
		catch (RestException ex)
		{
			_logger.FailedToCheckGuildAdminStatus(ex, guildId, discordUserId);
			return false;
		}
	}
}
