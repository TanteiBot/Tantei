// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Database.Models.Shikimori;
using PaperMalKing.Shikimori.UpdateProvider.Search;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.UpdatesProviders.Base;
using PaperMalKing.UpdatesProviders.Base.Colors;
using PaperMalKing.UpdatesProviders.Base.Features;
using PaperMalKing.UpdatesProviders.Base.Search;

namespace PaperMalKing.Shikimori.UpdateProvider;

[SlashCommand("shiki", "Commands for interacting with Shikimori", Contexts = [InteractionContextType.Guild])]
internal sealed class ShikiCommands : ApplicationCommandModule<ApplicationCommandContext>
{
	[SubSlashCommand("user", "Commands for managing user updates from Shikimori")]
	public sealed class ShikiUserCommands(
		ShikiUserService userService,
		ILogger<ShikiUserCommands> logger,
		InteractionResponseState responseState)
		: BaseUpdateProviderUserCommandsModule<ShikiUserService, ShikiUser>(userService, logger, responseState)
	{
		[SubSlashCommand("add", "Add your Shikimori account to being tracked")]
		public override Task AddUserCommand([SlashCommandParameter(Name = "username", Description = "Your username on Shikimori")] string? username = null) =>
			base.AddUserCommand(username);

		[SubSlashCommand("remove", "Remove your Shikimori account updates from being tracked")]
		public override Task RemoveUserCommand() => base.RemoveUserCommand();

		[SubSlashCommand("list", "List accounts of all tracked users on Shikimori in this server")]
		public override Task ListUsersCommand() => base.ListUsersCommand();

		[SubSlashCommand("removehere", "Stop sending your updates to this server")]
		public override Task RemoveUserHereCommand() => base.RemoveUserHereCommand();
	}

	[SubSlashCommand("features", "Manage your features for updates sent from Shikimori")]
	public sealed class ShikiUserFeaturesCommands(
		BaseUserFeaturesService<ShikiUser, ShikiUserFeatures> userFeaturesService,
		ILogger<ShikiUserFeaturesCommands> logger,
		InteractionResponseState responseState)
		: BaseUserFeaturesCommandsModule<ShikiUser, ShikiUserFeatures>(userFeaturesService, logger, responseState)
	{
		[SubSlashCommand("enable", "Enable features for your updates")]
		public override Task EnableFeatureCommand(
			[SlashCommandParameter(Name = "feature", Description = "Feature to enable", ChoicesProviderType = typeof(EnumChoiceProvider<FeaturesChoiceProvider<ShikiUserFeatures>, ShikiUserFeatures>))]
			string unparsedFeature) => base.EnableFeatureCommand(unparsedFeature);

		[SubSlashCommand("disable", "Disable features for your updates")]
		public override Task DisableFeatureCommand(
			[SlashCommandParameter(Name = "feature", Description = "Feature to disable", ChoicesProviderType = typeof(EnumChoiceProvider<FeaturesChoiceProvider<ShikiUserFeatures>, ShikiUserFeatures>))]
			string unparsedFeature) => base.DisableFeatureCommand(unparsedFeature);

		[SubSlashCommand("enabled", "Show features that are enabled for yourself")]
		public override Task EnabledFeaturesCommand() => base.EnabledFeaturesCommand();

		[SubSlashCommand("list", "Show all features that are available for updates from Shikimori")]
		public override Task ListFeaturesCommand() => base.ListFeaturesCommand();
	}

	[SubSlashCommand("colors", "Manage colors of your updates")]
	public sealed class ShikiColorsCommands(
		ILogger<ShikiColorsCommands> logger,
		CustomColorService<ShikiUser, ShikiUpdateType> colorService,
		InteractionResponseState responseState)
		: BaseColorsCommandsModule<ShikiUser, ShikiUpdateType>(logger, colorService, responseState)
	{
		[SubSlashCommand("set", "Set color for update type")]
		public override Task SetColor(
			[SlashCommandParameter(
				Name = "update-type",
				Description = "Type of update to set color for",
				ChoicesProviderType = typeof(EnumChoiceProvider<ColorsChoiceProvider<ShikiUpdateType>, ShikiUpdateType>))]
			string unparsedUpdateType,
			[SlashCommandParameter(Name = "color", Description = "Color code in hex like #FFFFFF")]
			string colorValue) => base.SetColor(unparsedUpdateType, colorValue);

		[SubSlashCommand("remove", "Restore default color for update type")]
		public override Task RemoveColor(
			[SlashCommandParameter(
				Name = "update-type",
				Description = "Type of update to restore default color for",
				ChoicesProviderType = typeof(EnumChoiceProvider<ColorsChoiceProvider<ShikiUpdateType>, ShikiUpdateType>))]
			string unparsedUpdateType) => base.RemoveColor(unparsedUpdateType);

		[SubSlashCommand("list", "Lists your overridden types")]
		public override Task ListOverridenColor() => base.ListOverridenColor();
	}

	[SubSlashCommand("search", "Search anime/manga on Shikimori")]
	public sealed class ShikiMediaSearchCommands(
		ShikiMediaSearchService searchService,
		InteractionResponseState responseState) : BotCommandsModule(responseState)
	{
		protected override bool IsResponseVisibleOnlyForRequester => true;

		[SubSlashCommand("anime", "Search anime")]
		public async Task SearchAnimeAsync(
			[SlashCommandParameter(Name = "title", Description = "title of the anime")] string title,
			[SlashCommandParameter(Name = "kind", Description = "Media kind to keep in the results", ChoicesProviderType = typeof(EnumChoiceProvider<MediaTypeChoiceProvider<AnimeKind>, AnimeKind>))]
			string? unparsedKind = null)
		{
			await this.DeferAsync();
			await searchService.SearchAnimeAsync(DiscordSearchInvocation.Create(this.Context), title, MediaTypeChoiceProvider<AnimeKind>.Parse(unparsedKind), CancellationToken.None);
		}

		[SubSlashCommand("manga", "Search manga")]
		public async Task SearchMangaAsync(
			[SlashCommandParameter(Name = "title", Description = "title of the manga")] string title,
			[SlashCommandParameter(Name = "kind", Description = "Media kind to keep in the results", ChoicesProviderType = typeof(EnumChoiceProvider<MediaTypeChoiceProvider<MangaKind>, MangaKind>))]
			string? unparsedKind = null)
		{
			await this.DeferAsync();
			await searchService.SearchMangaAsync(DiscordSearchInvocation.Create(this.Context), title, MediaTypeChoiceProvider<MangaKind>.Parse(unparsedKind), CancellationToken.None);
		}
	}
}
