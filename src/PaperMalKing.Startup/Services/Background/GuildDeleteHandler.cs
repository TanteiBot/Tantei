// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class GuildDeleteHandler(
	GuildManagementService guildManagementService,
	ILogger<GuildDeleteHandler> logger) : IGuildDeleteGatewayHandler
{
	public async ValueTask HandleAsync(GuildDeleteEventArgs arg)
	{
		if (arg.IsUnavailable)
		{
			logger.GuildBecameUnavailable(arg.GuildId);
			return;
		}

		logger.BotWasRemovedFromGuild(arg.GuildId);
		try
		{
			await guildManagementService.RemoveGuildAsync(arg.GuildId);
		}
#pragma warning disable CA1031
		catch (Exception ex)
#pragma warning restore CA1031
		{
			logger.RemovingGuildFromDbFailed(ex);
		}
	}
}
