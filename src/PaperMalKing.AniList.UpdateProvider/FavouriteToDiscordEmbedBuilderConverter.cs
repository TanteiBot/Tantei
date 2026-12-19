// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Humanizer;
using NetCord;
using NetCord.Rest;
using PaperMalKing.AniList.UpdateProvider.Search;
using PaperMalKing.AniList.Wrapper.Abstractions.Models;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Interfaces;
using PaperMalKing.Common;
using PaperMalKing.Database.Models.AniList;
using static PaperMalKing.AniList.UpdateProvider.Extensions;
using User = PaperMalKing.AniList.Wrapper.Abstractions.Models.User;

namespace PaperMalKing.AniList.UpdateProvider;

internal static class FavouriteToDiscordEmbedBuilderConverter
{
	private const string VoiceActorOccupation = "Voice Actor";

	private static EmbedProperties InitialFavouriteEmbedBuilder(ISiteUrlable value, User user, bool added, AniListUser dbUser)
	{
		var storedColor = dbUser.Colors.Find(added
			? static c => c.UpdateType == (byte)AniListUpdateType.FavouriteAdded
			: static c => c.UpdateType == (byte)AniListUpdateType.FavouriteRemoved);
		var defaultColor = added ? ProviderConstants.AniListBlue : ProviderConstants.AniListRed;
		var color = storedColor is not null ? new Color(storedColor.ColorValue) : defaultColor;

		var eb = new EmbedProperties().WithAniListAuthor(user).WithColor(color)
									  .WithDescription($"{(added ? "Added" : "Removed")} favourite").WithUrl(value.Url);
		if (value is IImageble imageble)
		{
			eb.WithThumbnail(imageble.Image?.ImageUrl);
		}

		return eb;
	}

	private static EmbedProperties AddShortMediaLink(this EmbedProperties eb, string fieldName, Media? media, TitleLanguage language) =>
		eb.AddShortMediaLink(fieldName, media, characterName: null, language);

	private static EmbedProperties AddShortMediaLink(this EmbedProperties eb, string fieldName, Media? media, string? characterName,
													 TitleLanguage language)
	{
		if (media is null)
		{
			return eb;
		}

		var link = DiscordHelpers.MaskedUrl(media.Title.GetTitle(language), media.Url);
		eb.AddField(fieldName, string.IsNullOrWhiteSpace(characterName) ? link : characterName + " from " + link, inline: true);
		return eb;
	}

	private static EmbedProperties AddDescription(this EmbedProperties eb, string? description, AniListUserFeatures features)
	{
		if (!features.HasFlag(AniListUserFeatures.Description) || string.IsNullOrWhiteSpace(description))
		{
			return eb;
		}

		return eb.AddFieldIfPresent("Description", NormalizeDescription(description).Trim().Truncate(DescriptionLimit));
	}

	public static EmbedProperties Convert(ResolvedFavourite favourite, User user, bool added, AniListUser dbUser)
	{
		return favourite switch
		{
			Media media => Convert(media, user, added, dbUser),
			Character character => Convert(character, user, added, dbUser),
			Staff staff => Convert(staff, user, added, dbUser),
			Studio studio => Convert(studio, user, added, dbUser),
		};
	}

	private static EmbedProperties Convert(Media media, User user, bool added, AniListUser dbUser)
	{
		var eb = InitialFavouriteEmbedBuilder(media, user, added, dbUser).WithMediaTitle(media, user.Options.TitleLanguage, dbUser.Features)
																		 .WithTotalSubEntries(media);
		eb.AddFieldIfPresent("Community score", AniListScoreFormatter.Format(media.AverageScore, user.MediaListOptions?.ScoreFormat ?? ScoreFormat.POINT_100),
			inline: true);
		eb.EnrichWithMediaInfo(media, user, dbUser.Features);
		eb.Description += $" {media.Type.Humanize(LetterCasing.Sentence)}";
		return eb;
	}

	private static EmbedProperties Convert(Character character, User user, bool added, AniListUser dbUser)
	{
		return InitialFavouriteEmbedBuilder(character, user, added, dbUser)
			   .WithTitle($"{character.Name.GetName(user.Options.TitleLanguage)} [Character]")
			   .AddDescription(character.Description, dbUser.Features)
			   .AddShortMediaLink("From", character.Media.Values.FirstOrDefault(), user.Options.TitleLanguage);
	}

	private static EmbedProperties Convert(Staff staff, User user, bool added, AniListUser dbUser)
	{
		var isVoiceActor = staff.PrimaryOccupations.Contains(VoiceActorOccupation, StringComparer.OrdinalIgnoreCase);
		var voicedRole = isVoiceActor ? BestVoicedRole(staff.CharacterMedia.Nodes) : null;
		var bestKnownWork = isVoiceActor ? voicedRole?.Node : staff.StaffMedia.Nodes.FirstOrDefault();
		var characterName = voicedRole?.Characters?.FirstOrDefault()?.Name.GetName(user.Options.TitleLanguage);

		return InitialFavouriteEmbedBuilder(staff, user, added, dbUser)
			   .WithTitle($"{staff.Name.GetName(user.Options.TitleLanguage)} [{staff.PrimaryOccupations.FirstOrDefault() ?? "Staff"}]")
			   .AddDescription(staff.Description, dbUser.Features)
			   .AddShortMediaLink("Known for", bestKnownWork, characterName, user.Options.TitleLanguage);
	}

	private static EmbedProperties Convert(Studio studio, User user, bool added, AniListUser dbUser)
	{
		return InitialFavouriteEmbedBuilder(studio, user, added, dbUser).WithTitle($"{studio.Name} [Studio]")
																	   .AddShortMediaLink("Known for", studio.Media.Nodes.FirstOrDefault(),
																		   user.Options.TitleLanguage);
	}

	private static CharacterMediaEdge? BestVoicedRole(IEnumerable<CharacterMediaEdge> edges) =>
		edges.Where(static edge => edge.Node is not null).MinBy(static edge => edge.CharacterRole ?? CharacterRole.Background);
}
