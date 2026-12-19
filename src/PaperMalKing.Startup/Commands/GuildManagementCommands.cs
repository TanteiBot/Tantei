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

		var perms = this.Context.Interaction.AppPermissions;
		if (!perms.HasFlag(Permissions.SendMessages))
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

		var perms = this.Context.Interaction.AppPermissions;
		if (!perms.HasFlag(Permissions.SendMessages))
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
		var parsedUserId = ulong.Parse(userId, CultureInfo.InvariantCulture);
		await userService.RemoveUserInGuildAsync(this.Context.Guild!.Id, parsedUserId);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully removed {parsedUserId.ToString(CultureInfo.InvariantCulture)} from being tracked in this server"));
	}

	[SubSlashCommand("forceremoveuser", "Remove this user from being tracked in this server")]
	public Task ForceRemoveUserCommand([SlashCommandParameter(Name = "user", Description = "Discord user to remove from being tracked")] User user)
		=> this.ForceRemoveUserCommand(user.Id.ToString(CultureInfo.InvariantCulture));
}
