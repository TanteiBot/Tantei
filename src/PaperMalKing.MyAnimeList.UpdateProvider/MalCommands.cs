// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Database.Models.MyAnimeList;
using PaperMalKing.MyAnimeList.UpdateProvider.Search;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.AnimeList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.MangaList;
using PaperMalKing.UpdatesProviders.Base;
using PaperMalKing.UpdatesProviders.Base.Colors;
using PaperMalKing.UpdatesProviders.Base.Features;
using PaperMalKing.UpdatesProviders.Base.Search;

namespace PaperMalKing.MyAnimeList.UpdateProvider;

[SlashCommand("mal", "Commands for interacting with MyAnimeList.net", Contexts = [InteractionContextType.Guild])]
internal sealed class MalCommands : ApplicationCommandModule<ApplicationCommandContext>
{
	[SubSlashCommand("user", "Commands for managing user updates from MyAnimeList.net")]
	public sealed class MalUserCommands(
		MalUserService userService,
		ILogger<MalUserCommands> logger,
		InteractionResponseState responseState)
		: BaseUpdateProviderUserCommandsModule<MalUserService, MalUser>(userService, logger, responseState)
	{
		[SubSlashCommand("add", "Add your MyAnimeList account to being tracked")]
		public override Task AddUserCommand([SlashCommandParameter(Name = "username", Description = "Your username on MyAnimeList.net")] string? username = null) =>
			base.AddUserCommand(username);

		[SubSlashCommand("remove", "Remove your MyAnimeList account updates from being tracked")]
		public override Task RemoveUserCommand() => base.RemoveUserCommand();

		[SubSlashCommand("list", "List accounts of all tracked users on MyAnimeList in this server")]
		public override Task ListUsersCommand() => base.ListUsersCommand();

		[SubSlashCommand("removehere", "Stop sending your updates to this server")]
		public override Task RemoveUserHereCommand() => base.RemoveUserHereCommand();
	}

	[SubSlashCommand("features", "Manage your features for updates sent from MyAnimeList.net")]
	public sealed class MalUserFeaturesCommands(
		BaseUserFeaturesService<MalUser, MalUserFeatures> userFeaturesService,
		ILogger<MalUserFeaturesCommands> logger,
		InteractionResponseState responseState)
		: BaseUserFeaturesCommandsModule<MalUser, MalUserFeatures>(userFeaturesService, logger, responseState)
	{
		[SubSlashCommand("enable", "Enable features for your updates")]
		public override Task EnableFeatureCommand(
			[SlashCommandParameter(Name = "feature", Description = "Feature to enable", ChoicesProviderType = typeof(EnumChoiceProvider<FeaturesChoiceProvider<MalUserFeatures>, MalUserFeatures>))]
			string unparsedFeature) => base.EnableFeatureCommand(unparsedFeature);

		[SubSlashCommand("disable", "Disable features for your updates")]
		public override Task DisableFeatureCommand(
			[SlashCommandParameter(Name = "feature", Description = "Feature to disable", ChoicesProviderType = typeof(EnumChoiceProvider<FeaturesChoiceProvider<MalUserFeatures>, MalUserFeatures>))]
			string unparsedFeature) => base.DisableFeatureCommand(unparsedFeature);

		[SubSlashCommand("enabled", "Show features that are enabled for yourself")]
		public override Task EnabledFeaturesCommand() => base.EnabledFeaturesCommand();

		[SubSlashCommand("list", "Show all features that are available for updates from MyAnimeList.net")]
		public override Task ListFeaturesCommand() => base.ListFeaturesCommand();
	}

	[SubSlashCommand("search", "Search anime and manga on MyAnimeList.net")]
	public sealed class MalSearchCommands(
		MalSearchService searchService,
		InteractionResponseState responseState) : BotCommandsModule(responseState)
	{
		protected override bool IsResponseVisibleOnlyForRequester => true;

		[SubSlashCommand("anime", "Search anime on MyAnimeList.net")]
		public async Task SearchAnimeCommand(
			[SlashCommandParameter(Name = "query", Description = "Title of the anime to search for")] string query,
			[SlashCommandParameter(Name = "type", Description = "Media type to keep in the results", ChoicesProviderType = typeof(EnumChoiceProvider<MediaTypeChoiceProvider<AnimeMediaType>, AnimeMediaType>))]
			string? unparsedMediaType = null)
		{
			await this.DeferAsync();
			await searchService.SearchAnimeAsync(
				DiscordSearchInvocation.Create(this.Context),
				query,
				MediaTypeChoiceProvider<AnimeMediaType>.Parse(unparsedMediaType),
				CancellationToken.None);
		}

		[SubSlashCommand("manga", "Search manga on MyAnimeList.net")]
		public async Task SearchMangaCommand(
			[SlashCommandParameter(Name = "query", Description = "Title of the manga to search for")] string query,
			[SlashCommandParameter(Name = "type", Description = "Media type to keep in the results", ChoicesProviderType = typeof(EnumChoiceProvider<MediaTypeChoiceProvider<MangaMediaType>, MangaMediaType>))]
			string? unparsedMediaType = null)
		{
			await this.DeferAsync();
			await searchService.SearchMangaAsync(
				DiscordSearchInvocation.Create(this.Context),
				query,
				MediaTypeChoiceProvider<MangaMediaType>.Parse(unparsedMediaType),
				CancellationToken.None);
		}
	}

	[SubSlashCommand("colors", "Manage colors of your updates")]
	public sealed class MalColorsCommands(
		ILogger<MalColorsCommands> logger,
		CustomColorService<MalUser, MalUpdateType> colorService,
		InteractionResponseState responseState)
		: BaseColorsCommandsModule<MalUser, MalUpdateType>(logger, colorService, responseState)
	{
		[SubSlashCommand("set", "Set color for update type")]
		public override Task SetColor(
			[SlashCommandParameter(Name = "update-type", Description = "Type of update to set color for", ChoicesProviderType = typeof(EnumChoiceProvider<ColorsChoiceProvider<MalUpdateType>, MalUpdateType>))]
			string unparsedUpdateType,
			[SlashCommandParameter(Name = "color", Description = "Color code in hex like #FFFFFF")]
			string colorValue) => base.SetColor(unparsedUpdateType, colorValue);

		[SubSlashCommand("remove", "Restore default color for update type")]
		public override Task RemoveColor(
			[SlashCommandParameter(
				Name = "update-type",
				Description = "Type of update to restore default color for",
				ChoicesProviderType = typeof(EnumChoiceProvider<ColorsChoiceProvider<MalUpdateType>, MalUpdateType>))]
			string unparsedUpdateType) => base.RemoveColor(unparsedUpdateType);

		[SubSlashCommand("list", "Lists your overridden types")]
		public override Task ListOverridenColor() => base.ListOverridenColor();
	}
}
