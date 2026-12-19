// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using NetCord;
using NetCord.Gateway;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal sealed record DiscordSearchInvocation : ISearchInvocation
{
	public required bool CanPostEmbed { get; init; }

	public required bool IncludeNsfw { get; init; }

	public required ulong DiscordUserId { get; init; }

	public required string RequesterDisplayName { get; init; }

	public required string? RequesterAvatarUrl { get; init; }

	public required ulong GuildId { get; init; }

	public required ulong ChannelId { get; init; }

	public required IPickerMessageTarget Target { get; init; }

	public static DiscordSearchInvocation Create(ApplicationCommandContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		var channel = context.Channel;
		var isThread = channel is GuildThread;
		var guild = context.Guild ?? throw new InvalidOperationException("Search commands must be invoked inside a guild.");
		var guildUser = context.User as GuildUser;
		var includeNsfw = ResolveIsNsfw(channel, guild);
		var avatarUrl = (guildUser?.GetGuildAvatarUrl() ?? context.User.GetAvatarUrl() ?? context.User.DefaultAvatarUrl).ToString(format: null, CultureInfo.InvariantCulture);
		return new()
		{
			CanPostEmbed = SearchChannelGate.CanPostEmbed(context.Interaction.AppPermissions, isThread),
			IncludeNsfw = includeNsfw,
			DiscordUserId = context.User.Id,
			RequesterDisplayName = guildUser?.Nickname ?? context.User.GlobalName ?? context.User.Username,
			RequesterAvatarUrl = avatarUrl,
			GuildId = guild.Id,
			ChannelId = channel.Id,
			Target = new DiscordPickerMessageTarget(context.Interaction, channel),
		};
	}

	private static bool ResolveIsNsfw(TextChannel channel, Guild guild)
	{
		if (channel is TextGuildChannel textGuildChannel)
		{
			return textGuildChannel.Nsfw;
		}

		if (channel is GuildThread thread && guild.Channels.TryGetValue(thread.ParentId, out var parent))
		{
			return parent is TextGuildChannel parentText ? parentText.Nsfw : parent is ForumGuildChannel parentForum && parentForum.Nsfw;
		}

		return false;
	}
}
