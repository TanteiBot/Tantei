// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using NetCord;
using PaperMalKing.Common;
using PaperMalKing.Database.Models;

namespace PaperMalKing.UpdatesProviders.Base;

public abstract class BaseUpdateProviderUserCommandsModule<TUpdateProviderUserService, TUser>(
	TUpdateProviderUserService userService,
	ILogger<BaseUpdateProviderUserCommandsModule<TUpdateProviderUserService, TUser>> logger,
	InteractionResponseState responseState) : BotCommandsModule(responseState)
	where TUpdateProviderUserService : BaseUpdateProviderUserService<TUser>
	where TUser : class, IUpdateProviderUser
{
	protected override bool IsResponseVisibleOnlyForRequester => false;

	public virtual async Task AddUserCommand(string? username = null)
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);

		using var scope = logger.AddUserScope(username);
		logger.StartAddingUser(username, this.Context.User, userService.Name);
		BaseUser user;

		try
		{
			user = await userService.AddUserAsync(this.Context.User.Id, this.Context.Guild!.Id, username);
		}
		catch (Exception ex)
		{
			logger.FailAddingUser(ex, username, this.Context.User, userService.Name);
			throw;
		}

		logger.SuccessfullyAddedUser(username, this.Context.User, userService.Name);

		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully added {user.Username} to {userService.Name} update checker"));
	}

	public virtual async Task RemoveUserCommand()
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);

		var displayName = (this.Context.User as GuildUser)?.Nickname ?? this.Context.User.GlobalName ?? this.Context.User.Username;
		using var scope = logger.RemoveUserScope(displayName);
		logger.StartRemovingUser(this.Context.User, userService.Name);

		try
		{
			userService.RemoveUser(this.Context.User.Id);
		}
		catch (Exception ex)
		{
			logger.FailRemovingUser(ex, this.Context.User, userService.Name);
			throw;
		}

		logger.SuccessfullyRemovedUser(this.Context.User, userService.Name);

		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully removed yourself from {userService.Name} update checker"));
	}

	public virtual async Task RemoveUserHereCommand()
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);
		using var scope = logger.RemoveUserInGuildScope(this.Context.User.Username, this.Context.Guild!.Name);

		await userService.RemoveUserHereAsync(this.Context.User.Id, this.Context.Guild.Id);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed("Now your updates won't appear in this server"));
	}

	public virtual async Task ListUsersCommand()
	{
		await this.DeferAsync();
		using var logScope = CreateLoggerScope(logger, this.Context);
		const int discordDescriptionLimit = 2048;
		var sb = new StringBuilder();
		var i = 1;
		foreach (var user in userService.ListUsers(this.Context.Guild!.Id))
		{
			if (sb.Length + user.Username.Length <= discordDescriptionLimit)
			{
				sb.AppendLine(CultureInfo.InvariantCulture,
					$"{i++}. {user.Username} {(user.DiscordUser is null ? "" : DiscordHelpers.ToDiscordMention(user.DiscordUser.DiscordUserId))}");
			}
			else if (sb.Length + "…".Length <= discordDescriptionLimit)
			{
				sb.Append('…');
			}
			else
			{
				break;
			}
		}

		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed("Users").WithDescription(sb.ToString()));
	}
}
