// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using PaperMalKing.Database;
using PaperMalKing.Startup.Data;
using PaperMalKing.Startup.Exceptions;
using PaperMalKing.Startup.Web.Guilds;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Services;

internal sealed class UpdatePublishingService(
	ILogger<UpdatePublishingService> _logger,
	GatewayClient _gatewayClient,
	IDbContextFactory<DatabaseContext> _dbContextFactory,
	UpdateProvidersConfigurationService _updateProvidersConfigurationService,
	ILoggerFactory _loggerFactory)
{
	private readonly ConcurrentDictionary<ulong, UpdatePoster> _updatePosters = new();
	private int _initialized;

	[SuppressMessage("Roslynator", "RCS1261:Resource can be disposed asynchronously", Justification = "Sqlite does not support async")]
	public async Task InitializeAsync(CancellationToken cancellationToken)
	{
		if (Interlocked.Exchange(ref this._initialized, 1) != 0)
		{
			return;
		}

		Database.Models.DiscordGuild[] guilds;
		using (var db = _dbContextFactory.CreateDbContext())
		{
			guilds = db.DiscordGuilds.TagWith("Query guild to save posting channels").TagWithCallSite().AsNoTracking().ToArray();
		}

		_logger.StartingQueryingPostingChannels();
		foreach (var guild in guilds)
		{
			_logger.TryingToGetGuildWithId(guild.DiscordGuildId);
			if (!_gatewayClient.Cache.Guilds.TryGetValue(guild.DiscordGuildId, out var discordGuild))
			{
				_logger.GuildNotFoundInCache(guild.DiscordGuildId);
				continue;
			}

			_logger.LoadedGuild(discordGuild);
			TextChannel? channel = discordGuild.Channels.TryGetValue(guild.PostingChannelId, out var cachedChannel)
				? cachedChannel as TextChannel
				: null;

			if (channel is null)
			{
				try
				{
					channel = await _gatewayClient.Rest.GetChannelAsync(guild.PostingChannelId, cancellationToken: cancellationToken) as TextChannel;
				}
				catch (Exception ex) when (DiscordUserGuildsClient.IsTransientDiscordError(ex, cancellationToken))
				{
					_logger.FailedToResolvePostingChannel(ex, guild.DiscordGuildId, guild.PostingChannelId);
					continue;
				}
			}

			_logger.LoadedChannelInGuild(channel, discordGuild);
			if (channel is not null)
			{
				this.AddChannel(channel);
			}
			else
			{
				_logger.PostingChannelCouldNotBeResolved(guild.DiscordGuildId, guild.PostingChannelId);
			}
		}

		foreach (var provider in _updateProvidersConfigurationService.Providers.Values)
		{
			provider.UpdateFoundEvent += this.PublishUpdatesAsync;
			provider.StartOrRestartAfter(TimeSpan.FromSeconds(5));
		}

		_logger.EndedQueryingPostingChannels();
	}

	public void RemoveChannel(ulong id)
	{
		if (this._updatePosters.TryRemove(id, out var updatePoster))
		{
			updatePoster.Dispose();
		}
		else
		{
			throw new GuildManagementException("Couldn't remove or update channel");
		}
	}

	public bool AddChannel(TextChannel channel) => this._updatePosters.TryAdd(channel.Id, new(_loggerFactory.CreateLogger<UpdatePoster>(), channel));

	public void UpdateChannel(ulong key, TextChannel updatedValue)
	{
		this.RemoveChannel(key);
		this.AddChannel(updatedValue);
	}

	private async Task PublishUpdatesAsync(object? sender, UpdateFoundEventArgs args)
	{
		var tasks = new List<Task>(args.DiscordUser.Guilds.Count);

		try
		{
			await Task.WhenAll(args.DiscordUser.Guilds.Select(g => g.PostingChannelId).Select(i => this._updatePosters[i].PreparePostingUpdatesAsync()));

			await foreach (var update in args.Update.GetUpdateContentsAsync())
			{
				tasks.AddRange(args.DiscordUser.Guilds.Select(guild => this._updatePosters[guild.PostingChannelId].PostUpdateAsync(update)));

				await Task.WhenAll(tasks);

				tasks.Clear();
			}
		}
		finally
		{
			foreach (var guild in args.DiscordUser.Guilds)
			{
				this._updatePosters[guild.PostingChannelId].FinishPostingUpdates();
			}
		}
	}
}
