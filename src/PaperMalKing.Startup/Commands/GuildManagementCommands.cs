// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Common.Attributes;
using PaperMalKing.Startup.Services;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Commands;

[SlashCommand("sm", "Commands for managing server", Contexts = [InteractionContextType.Guild], DefaultGuildPermissions = Permissions.ManageGuild)]
[OwnerOrPermissions(Permissions.ManageGuild)]
internal sealed class GuildManagementCommands(
	GuildManagementService managementService,
	GeneralUserService userService,
	ILogger<GuildManagementCommands> logger,
	InteractionResponseState responseState) : BotCommandsModule(responseState)
{
	protected override bool IsResponseVisibleOnlyForRequester => false;

	[SubSlashCommand("set", "Sets channel to post updates to")]
	public async Task SetChannelCommand([SlashCommandParameter(Name = "channel", Description = "Channel updates should be posted")] TextGuildChannel? channel = null)
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);
		var targetChannel = channel ?? this.Context.Channel as TextGuildChannel;
		if (targetChannel is null)
		{
			await this.EditResponseAsync(EmbedTemplate.ErrorEmbed("You can't set posting channel to category or to a thread"));
			return;
		}

		if (!await this.CanSendMessagesAsync(targetChannel))
		{
			await this.EditResponseAsync(EmbedTemplate.ErrorEmbed(
				$"Bot wouldn't be able to send updates to channel <#{targetChannel.Id}> because it lacks permission to send messages",
				"Permissions error"));
			return;
		}

		await managementService.SetChannelAsync(targetChannel.GuildId, targetChannel.Id);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully set <#{targetChannel.Id}>"));
	}

	[SubSlashCommand("update", "Updates channel where updates are posted")]
	public async Task UpdateChannelCommand([SlashCommandParameter(Name = "channel", Description = "New channel where updates should be posted")] TextGuildChannel? channel = null)
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);
		var targetChannel = channel ?? this.Context.Channel as TextGuildChannel;
		if (targetChannel is null)
		{
			await this.EditResponseAsync(EmbedTemplate.ErrorEmbed("You can't set posting channel to category or to a thread"));
			return;
		}

		if (!await this.CanSendMessagesAsync(targetChannel))
		{
			await this.EditResponseAsync(EmbedTemplate.ErrorEmbed(
				$"Bot wouldn't be able to send updates to channel <#{targetChannel.Id}> because it lacks permission to send messages",
				"Permissions error"));
			return;
		}

		await managementService.UpdateChannelAsync(targetChannel.GuildId, targetChannel.Id);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully updated to <#{targetChannel.Id}>"));
	}

	[SubSlashCommand("removeserver", "Remove this server from being tracked")]
	public async Task RemoveGuildCommand()
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);
		await managementService.RemoveGuildAsync(this.Context.Guild!.Id);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed("Successfully removed this server from being tracked"));
	}

	[SubSlashCommand("force-remove-user-by-id", "Remove this user from being tracked in this server")]
	public async Task ForceRemoveUserCommand([SlashCommandParameter(Name = "user-id", Description = "Discord user's id which should be removed from being tracked")] string userId)
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);
		if (!ulong.TryParse(userId, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedUserId))
		{
			await this.EditResponseAsync(EmbedTemplate.ErrorEmbed($"'{userId}' is not a valid user ID."));
			return;
		}

		await userService.RemoveUserInGuildAsync(this.Context.Guild!.Id, parsedUserId);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully removed {parsedUserId.ToString(CultureInfo.InvariantCulture)} from being tracked in this server"));
	}

	[SubSlashCommand("forceremoveuser", "Remove this user from being tracked in this server")]
	public Task ForceRemoveUserCommand([SlashCommandParameter(Name = "user", Description = "Discord user to remove from being tracked")] User user)
		=> this.ForceRemoveUserCommand(user.Id.ToString(CultureInfo.InvariantCulture));

	private async Task<bool> CanSendMessagesAsync(TextGuildChannel targetChannel)
	{
		var guild = this.Context.Guild ?? (this.Context.Client.Cache.Guilds.TryGetValue(targetChannel.GuildId, out var cachedGuild) ? cachedGuild : null);
		if (guild is null)
		{
			return false;
		}

		var botId = this.Context.Client.Cache.User?.Id ?? (await this.Context.Client.Rest.GetCurrentUserAsync()).Id;
		var botMember = guild.Users.TryGetValue(botId, out var cachedMember)
			? cachedMember
			: await this.Context.Client.Rest.GetGuildUserAsync(guild.Id, botId);
		var perms = botMember.GetChannelPermissions(guild, targetChannel);
		return perms.HasFlag(Permissions.Administrator) || perms.HasFlag(Permissions.SendMessages);
	}
}
