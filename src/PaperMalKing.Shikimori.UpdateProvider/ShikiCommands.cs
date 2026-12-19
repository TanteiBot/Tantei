// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;
using Microsoft.Extensions.Logging;
using PaperMalKing.Common;
using PaperMalKing.Database.Models.Shikimori;
using PaperMalKing.Shikimori.UpdateProvider.Search;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.UpdatesProviders.Base;
using PaperMalKing.UpdatesProviders.Base.Colors;
using PaperMalKing.UpdatesProviders.Base.Features;
using PaperMalKing.UpdatesProviders.Base.Search;

namespace PaperMalKing.Shikimori.UpdateProvider;

[SlashCommandGroup("shiki", "Commands for interacting with Shikimori")]
[SlashModuleLifespan(SlashModuleLifespan.Singleton)]
[GuildOnly]
[SlashRequireGuild]
internal sealed class ShikiCommands : ApplicationCommandModule
{
	[SlashCommandGroup("user", "Commands for managing user updates from Shikimori")]
	[SlashModuleLifespan(SlashModuleLifespan.Singleton)]
	public sealed class ShikiUserCommands(ShikiUserService userService, ILogger<ShikiUserCommands> logger) : BaseUpdateProviderUserCommandsModule<ShikiUserService, ShikiUser>(userService, logger)
	{
		[SlashCommand("add", "Add your Shikimori account to being tracked")]
		public override Task AddUserCommand(InteractionContext context, [Option(nameof(username), "Your username on Shikimori")] string? username = null) =>
			base.AddUserCommand(context, username);

		[SlashCommand("remove", "Remove your Shikimori account updates from being tracked")]
		public override Task RemoveUserCommand(InteractionContext context) => base.RemoveUserCommand(context);

		[SlashCommand("list", "List accounts of all tracked users on Shikimori in this server")]
		public override Task ListUsersCommand(InteractionContext context) => base.ListUsersCommand(context);

		[SlashCommand("removehere", "Stop sending your updates to this server")]
		public override Task RemoveUserHereCommand(InteractionContext context) => base.RemoveUserHereCommand(context);
	}

	[SlashCommandGroup("features", "Manage your features for updates sent from Shikimori")]
	[SlashModuleLifespan(SlashModuleLifespan.Singleton)]
	public sealed class ShikiUserFeaturesCommands(BaseUserFeaturesService<ShikiUser, ShikiUserFeatures> userFeaturesService, ILogger<ShikiUserFeaturesCommands> logger)
		: BaseUserFeaturesCommandsModule<ShikiUser, ShikiUserFeatures>(userFeaturesService, logger)
	{
		[SlashCommand("enable", "Enable features for your updates")]
		public override Task EnableFeatureCommand(InteractionContext context,
								[ChoiceProvider(typeof(EnumChoiceProvider<FeaturesChoiceProvider<ShikiUserFeatures>, ShikiUserFeatures>)),
								Option("feature", "Feature to enable")]
								string unparsedFeature) => base.EnableFeatureCommand(context, unparsedFeature);

		[SlashCommand("disable", "Disable features for your updates")]
		public override Task DisableFeatureCommand(InteractionContext context,
								[ChoiceProvider(typeof(EnumChoiceProvider<FeaturesChoiceProvider<ShikiUserFeatures>, ShikiUserFeatures>)),
								Option("feature", "Feature to disable")]
								string unparsedFeature) => base.DisableFeatureCommand(context, unparsedFeature);

		[SlashCommand("enabled", "Show features that are enabled for yourself")]
		public override Task EnabledFeaturesCommand(InteractionContext context) => base.EnabledFeaturesCommand(context);

		[SlashCommand("list", "Show all features that are available for updates from Shikimori")]
		public override Task ListFeaturesCommand(InteractionContext context) => base.ListFeaturesCommand(context);
	}

	[SlashCommandGroup("colors", "Manage colors of your updates")]
	[SlashModuleLifespan(SlashModuleLifespan.Singleton)]
	public sealed class ShikiColorsCommands(ILogger<ShikiColorsCommands> logger, CustomColorService<ShikiUser, ShikiUpdateType> colorService)
		: BaseColorsCommandsModule<ShikiUser, ShikiUpdateType>(logger, colorService)
	{
		[SlashCommand("set", "Set color for update type")]
		public override Task SetColor(InteractionContext context,
								   [ChoiceProvider(typeof(EnumChoiceProvider<ColorsChoiceProvider<ShikiUpdateType>, ShikiUpdateType>)), Option("updateType", "Type of update to set color for")] string unparsedUpdateType,
								   [Option("color", "Color code in hex like #FFFFFF")] string colorValue) => base.SetColor(context, unparsedUpdateType, colorValue);

		[SlashCommand("remove", "Restore default color for update type")]
		public override Task RemoveColor(InteractionContext context, [ChoiceProvider(typeof(EnumChoiceProvider<ColorsChoiceProvider<ShikiUpdateType>, ShikiUpdateType>)),
																	  Option("updateType", "Type of update to restore default color for")] string unparsedUpdateType) => base.RemoveColor(context, unparsedUpdateType);

		[SlashCommand("list", "Lists your overridden types")]
		public override Task ListOverridenColor(InteractionContext context) => base.ListOverridenColor(context);
	}

	[SlashCommandGroup("search", "Search anime/manga on Shikimori")]
	[SlashModuleLifespan(SlashModuleLifespan.Singleton)]
	public sealed class ShikiMediaSearchCommands(ShikiMediaSearchService searchService) : BotCommandsModule
	{
		protected override bool IsResponseVisibleOnlyForRequester => true;

		[SlashCommand("anime", "Search anime")]
		public Task SearchAnimeAsync(InteractionContext context,
									 [Option("title", "title of the anime")] string title,
									 [ChoiceProvider(typeof(EnumChoiceProvider<MediaTypeChoiceProvider<AnimeKind>, AnimeKind>)),
									  Option("kind", "Media kind to keep in the results")] string? unparsedKind = null) =>
			searchService.SearchAnimeAsync(DiscordSearchInvocation.Create(context), title, MediaTypeChoiceProvider<AnimeKind>.Parse(unparsedKind), CancellationToken.None);

		[SlashCommand("manga", "Search manga")]
		public Task SearchMangaAsync(InteractionContext context,
									 [Option("title", "title of the manga")] string title,
									 [ChoiceProvider(typeof(EnumChoiceProvider<MediaTypeChoiceProvider<MangaKind>, MangaKind>)),
									  Option("kind", "Media kind to keep in the results")] string? unparsedKind = null) =>
			searchService.SearchMangaAsync(DiscordSearchInvocation.Create(context), title, MediaTypeChoiceProvider<MangaKind>.Parse(unparsedKind), CancellationToken.None);
	}
}