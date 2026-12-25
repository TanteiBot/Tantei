// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.AniList.UpdateProvider.Search;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.Common;
using PaperMalKing.Database.Models.AniList;
using PaperMalKing.UpdatesProviders.Base;
using PaperMalKing.UpdatesProviders.Base.Colors;
using PaperMalKing.UpdatesProviders.Base.Features;
using PaperMalKing.UpdatesProviders.Base.Search;

namespace PaperMalKing.AniList.UpdateProvider;

[SlashCommand("anilist", "Commands for interacting with AniList.co", Contexts = [InteractionContextType.Guild])]
internal sealed class AniListCommands : ApplicationCommandModule<ApplicationCommandContext>
{
	[SubSlashCommand("user", "Commands for managing user updates from AniList.co")]
	public sealed class AniListUserCommands(
		AniListUserService userService,
		ILogger<AniListUserCommands> logger,
		InteractionResponseState responseState)
		: BaseUpdateProviderUserCommandsModule<AniListUserService, AniListUser>(userService, logger, responseState)
	{
		[SubSlashCommand("add", "Add your AniList account to being tracked")]
		public override Task AddUserCommand([SlashCommandParameter(Name = "username", Description = "Your username on AniList")] string? username = null) =>
			base.AddUserCommand(username);

		[SubSlashCommand("remove", "Remove your AniList account updates from being tracked")]
		public override Task RemoveUserCommand() => base.RemoveUserCommand();

		[SubSlashCommand("list", "List accounts of all tracked users on AniList in this server")]
		public override Task ListUsersCommand() => base.ListUsersCommand();

		[SubSlashCommand("removehere", "Stop sending your updates to this server")]
		public override Task RemoveUserHereCommand() => base.RemoveUserHereCommand();
	}

	[SubSlashCommand("features", "Manage your features for updates sent from AniList.co")]
	public sealed class AniListUserFeaturesCommands(
		BaseUserFeaturesService<AniListUser, AniListUserFeatures> userFeaturesService,
		ILogger<AniListUserFeaturesCommands> logger,
		InteractionResponseState responseState)
		: BaseUserFeaturesCommandsModule<AniListUser, AniListUserFeatures>(userFeaturesService, logger, responseState)
	{
		[SubSlashCommand("enable", "Enable features for your updates")]
		public override Task EnableFeatureCommand(
			[SlashCommandParameter(Name = "feature", Description = "Feature to enable", ChoicesProviderType = typeof(EnumChoiceProvider<FeaturesChoiceProvider<AniListUserFeatures>, AniListUserFeatures>))]
			string unparsedFeature) => base.EnableFeatureCommand(unparsedFeature);

		[SubSlashCommand("disable", "Disable features for your updates")]
		public override Task DisableFeatureCommand(
			[SlashCommandParameter(Name = "feature", Description = "Feature to disable", ChoicesProviderType = typeof(EnumChoiceProvider<FeaturesChoiceProvider<AniListUserFeatures>, AniListUserFeatures>))]
			string unparsedFeature) => base.DisableFeatureCommand(unparsedFeature);

		[SubSlashCommand("enabled", "Show features that are enabled for yourself")]
		public override Task EnabledFeaturesCommand() => base.EnabledFeaturesCommand();

		[SubSlashCommand("list", "Show all features that are available for updates from AniList.co")]
		public override Task ListFeaturesCommand() => base.ListFeaturesCommand();
	}

	[SubSlashCommand("colors", "Manage colors of your updates")]
	public sealed class AniListColorsCommands(
		ILogger<AniListColorsCommands> logger,
		CustomColorService<AniListUser, AniListUpdateType> customColorService,
		InteractionResponseState responseState)
		: BaseColorsCommandsModule<AniListUser, AniListUpdateType>(logger, customColorService, responseState)
	{
		[SubSlashCommand("set", "Set color for update type")]
		public override Task SetColor(
			[SlashCommandParameter(
				Name = "update-type",
				Description = "Type of update to set color for",
				ChoicesProviderType = typeof(EnumChoiceProvider<ColorsChoiceProvider<AniListUpdateType>, AniListUpdateType>))]
			string unparsedUpdateType,
			[SlashCommandParameter(Name = "color", Description = "Color code in hex like #FFFFFF")]
			string colorValue) => base.SetColor(unparsedUpdateType, colorValue);

		[SubSlashCommand("remove", "Restore default color for update type")]
		public override Task RemoveColor(
			[SlashCommandParameter(
				Name = "update-type",
				Description = "Type of update to restore default color for",
				ChoicesProviderType = typeof(EnumChoiceProvider<ColorsChoiceProvider<AniListUpdateType>, AniListUpdateType>))]
			string unparsedUpdateType) => base.RemoveColor(unparsedUpdateType);

		[SubSlashCommand("list", "Lists your overridden types")]
		public override Task ListOverridenColor() => base.ListOverridenColor();
	}

	[SubSlashCommand("search", "Search anime/manga on anilist")]
	public sealed class AniListMediaSearchCommands(
		AniListMediaSearchService searchService,
		InteractionResponseState responseState) : BotCommandsModule(responseState)
	{
		protected override bool IsResponseVisibleOnlyForRequester => true;

		[SubSlashCommand("anime", "Search anime")]
		public async Task SearchAnimeAsync(
			[SlashCommandParameter(Name = "title", Description = "title of the anime")] string title,
			[SlashCommandParameter(Name = "format", Description = "Media format to keep in the results", ChoicesProviderType = typeof(EnumChoiceProvider<AnimeMediaFormatChoiceProvider, MediaFormat>))]
			string? unparsedFormat = null)
		{
			await this.DeferAsync();
			await searchService.SearchAnimeAsync(DiscordSearchInvocation.Create(this.Context), title, AnimeMediaFormatChoiceProvider.Parse(unparsedFormat), CancellationToken.None);
		}

		[SubSlashCommand("manga", "Search manga")]
		public async Task SearchMangaAsync(
			[SlashCommandParameter(Name = "title", Description = "title of the manga")] string title,
			[SlashCommandParameter(Name = "format", Description = "Media format to keep in the results", ChoicesProviderType = typeof(EnumChoiceProvider<MangaMediaFormatChoiceProvider, MediaFormat>))]
			string? unparsedFormat = null)
		{
			await this.DeferAsync();
			await searchService.SearchMangaAsync(DiscordSearchInvocation.Create(this.Context), title, MangaMediaFormatChoiceProvider.Parse(unparsedFormat), CancellationToken.None);
		}
	}
}
