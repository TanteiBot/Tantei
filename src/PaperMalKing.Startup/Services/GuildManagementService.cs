// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using PaperMalKing.Database;
using PaperMalKing.Database.Models;
using PaperMalKing.Startup.Exceptions;

namespace PaperMalKing.Startup.Services;

[SuppressMessage("Roslynator", "RCS1261:Resource can be disposed asynchronously", Justification = "Sqlite does not support async")]
internal sealed class GuildManagementService(
	ILogger<GuildManagementService> _logger,
	IDbContextFactory<DatabaseContext> _dbContextFactory,
	UpdatePublishingService _updatePublishingService,
	GatewayClient _gatewayClient)
{
	public async Task<DiscordGuild> SetChannelAsync(ulong guildId, ulong channelId)
	{
		using var db = _dbContextFactory.CreateDbContext();
		var guild = db.GetGuildById(guildId);
		if (guild != null)
		{
			throw new GuildManagementException("Server already have channel to post updates into", guildId, channelId);
		}

		var dGuild = _gatewayClient.Cache.Guilds[guildId];
		_logger.SettingChannelForGuild(dGuild, channelId);

		guild = new()
		{
			DiscordGuildId = guildId,
			PostingChannelId = channelId,
			Users = [],
		};
		db.DiscordGuilds.Add(guild);
		await db.SaveChangesAndThrowOnNoneAsync();
		var chn = (TextChannel)await _gatewayClient.Rest.GetChannelAsync(channelId);
		_updatePublishingService.AddChannel(chn);
		return guild;
	}

	public async Task RemoveGuildAsync(ulong guildId)
	{
		using var db = _dbContextFactory.CreateDbContext();
		var guild = db.DiscordGuilds.TagWith("Query guild to remove it").TagWithCallSite().FirstOrDefault(guild => guild.DiscordGuildId == guildId) ??
					throw new GuildManagementException("You can't remove this server from posting updates", guildId);
		_logger.RemovingGuild(guildId);

		db.DiscordGuilds.Where(g => g.DiscordGuildId == guildId).ExecuteDelete();
		_updatePublishingService.RemoveChannel(guild.PostingChannelId);
		await db.SaveChangesAndThrowOnNoneAsync();
	}

	public async Task UpdateChannelAsync(ulong guildId, ulong channelId)
	{
		using var db = _dbContextFactory.CreateDbContext();
		var guild = db.GetGuildById(guildId) ??
			throw new GuildManagementException("You can't update channel for posting updates without setting it first", guildId, channelId);
		if (guild.PostingChannelId == channelId)
		{
			throw new GuildManagementException("You can't update channel to the same channel", guildId, channelId);
		}

		var discordGuild = _gatewayClient.Cache.Guilds[guildId];
		discordGuild.Channels.TryGetValue(guild.PostingChannelId, out var currentChannel);
		discordGuild.Channels.TryGetValue(channelId, out var newChannel);
		_logger.UpdatingChannel(
			discordGuild,
			currentChannel?.Id ?? guild.PostingChannelId,
			newChannel?.Id ?? channelId);
		var opci = guild.PostingChannelId;
		guild.PostingChannelId = channelId;
		await db.SaveChangesAndThrowOnNoneAsync();
		_updatePublishingService.UpdateChannel(opci, (TextChannel)await _gatewayClient.Rest.GetChannelAsync(channelId));
	}
}
