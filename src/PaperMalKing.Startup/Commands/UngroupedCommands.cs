// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Common.Attributes;
using PaperMalKing.Startup.Web;

namespace PaperMalKing.Startup.Commands;

internal sealed class UngroupedCommands(
	ILogger<UngroupedCommands> logger,
	ApplicationOwnerService applicationOwnerService,
	InteractionResponseState responseState) : BotCommandsModule(responseState)
{
	private static readonly Color BlueColor = new(0x3498DB);
	private static readonly Color DarkBlueColor = new(0x206694);
	private static EmbedProperties? _aboutEmbed;

	protected override bool IsResponseVisibleOnlyForRequester => false;

	[SlashCommand("say", "Sends embed in selected channel with selected text", Contexts = [InteractionContextType.Guild], DefaultGuildPermissions = Permissions.ManageGuild)]
	[OwnerOrPermissions(Permissions.ManageGuild)]
	public async Task SayCommand(
		[SlashCommandParameter(Name = "channel", Description = "Channel where the embed will be sent")] TextChannel channelToSayIn,
		[SlashCommandParameter(Name = "text", Description = "Text to send")] string messageContent)
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);
		if (string.IsNullOrWhiteSpace(messageContent))
		{
			await this.EditResponseAsync(EmbedTemplate.ErrorEmbed("Message's content shouldn't be empty"));
			return;
		}

		var embed = new EmbedProperties
		{
			Description = messageContent.Replace("@everyone", "@\u200beveryone", StringComparison.Ordinal)
										.Replace("@here", "@\u200bhere", StringComparison.Ordinal),
			Timestamp = TimeProvider.System.GetUtcNow(),
			Color = BlueColor,
			Author = new EmbedAuthorProperties
			{
				Name = this.Context.User.GlobalName ?? this.Context.User.Username,
				IconUrl = (this.Context.User.GetAvatarUrl() ?? this.Context.User.DefaultAvatarUrl).ToString(format: null, CultureInfo.InvariantCulture),
			},
		};

		try
		{
			await channelToSayIn.SendMessageAsync(new MessageProperties { Embeds = [embed] });
			await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Sent message to <#{channelToSayIn.Id}>"));
		}
#pragma warning disable CA1031, ERP022
		catch
		{
			await this.ModifyResponseAsync(options => options.Content = "Couldn't send message. Check permissions for bot and try again.");
		}
#pragma warning restore
	}

	[SlashCommand("about", "Displays info about bot", Contexts = [InteractionContextType.Guild])]
	[SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1118:Parameter should not span multiple lines", Justification = "We format versions in multi-line string")]
	public async Task AboutCommand()
	{
		using var scope = CreateLoggerScope(logger, this.Context);
		if (_aboutEmbed is not null)
		{
			await this.RespondAsync(InteractionCallback.Message(new InteractionMessageProperties { Embeds = [_aboutEmbed] }));
			return;
		}

		var ownerIds = applicationOwnerService.OwnerIds;
		var owners = ownerIds.Select(DiscordHelpers.ToDiscordMention).ToArray();
		const string botVersion = GitVersionInformation.MajorMinorPatch;
		var dotnetVersion = Environment.Version.ToString(3);
		var netCordInfoVersion = typeof(GatewayClient).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
		var plusIndex = netCordInfoVersion.IndexOf('+', StringComparison.Ordinal);
		var netCordVersion = plusIndex >= 0 ? netCordInfoVersion[..plusIndex] : netCordInfoVersion;

		const string commitId = GitVersionInformation.ShortSha;
		var commitDate = DateTimeOffset.ParseExact(GitVersionInformation.CommitDate, "o", CultureInfo.InvariantCulture);
		const string desc = "Tantei is bot designed to automatically track and send to Discord its users updates from MyAnimeList, AniList, Shikimori.";

		const string sourceCodeLink = "https://github.com/TanteiBot/Tantei";

		var versions = $"""
						Bot version - {botVersion}
						Commit - {DiscordHelpers.MaskedUrl(commitId, $"{sourceCodeLink}/tree/{commitId}")}
						Commit date - {new Timestamp(commitDate, TimestampStyle.ShortDateTime).ToString(format: null, CultureInfo.InvariantCulture)}
						NetCord version - {netCordVersion}
						.NET version - {dotnetVersion}
						""";

		var embed = new EmbedProperties
		{
			Title = "About",
			Url = sourceCodeLink,
			Description = desc,
			Color = DarkBlueColor,
		}
		.WithThumbnail((this.Context.Client.Cache.User?.GetAvatarUrl() ?? this.Context.Client.Cache.User?.DefaultAvatarUrl)?.ToString(format: null, CultureInfo.InvariantCulture))
		.AddField("Links", DiscordHelpers.MaskedUrl("Source code", sourceCodeLink), inline: true)
		.AddFieldIfPresent(owners.Length > 1 ? "Contacts" : "Contact", owners.JoinToString('\n'), inline: true)
		.AddField("Versions", versions);

		if (ownerIds.Count > 0)
		{
			Interlocked.Exchange(ref _aboutEmbed, embed);
		}

		await this.RespondAsync(InteractionCallback.Message(new InteractionMessageProperties { Embeds = [embed] }));
	}
}
