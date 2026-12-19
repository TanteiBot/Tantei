// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using PaperMalKing.Database;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class GuildUserRemoveHandler(
	IDbContextFactory<DatabaseContext> dbContextFactory,
	GeneralUserService userService,
	ILogger<GuildUserRemoveHandler> logger) : IGuildUserRemoveGatewayHandler
{
	[SuppressMessage("Roslynator", "RCS1261:Resource can be disposed asynchronously", Justification = "Sqlite does not support async")]
	public async ValueTask HandleAsync(GuildUserRemoveEventArgs arg)
	{
		logger.UserLeftGuild(arg.User, arg.GuildId);
		try
		{
			bool userExists;
			using (var db = dbContextFactory.CreateDbContext())
			{
				userExists = db.DiscordUserExists(arg.User.Id);
			}

			if (!userExists)
			{
				logger.UserThatLeftWasNotInDb(arg.User);
				return;
			}

			await userService.RemoveUserInGuildAsync(arg.GuildId, arg.User.Id);
		}
#pragma warning disable CA1031
		catch (Exception ex)
#pragma warning restore CA1031
		{
			logger.TaskOnRemovingUserFailed(ex);
		}
	}
}
