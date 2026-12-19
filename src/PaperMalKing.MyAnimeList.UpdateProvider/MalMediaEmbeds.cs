// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Humanizer;
using NetCord;
using NetCord.Rest;
using PaperMalKing.Common;
using PaperMalKing.Database.Models.MyAnimeList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.AnimeList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.Base;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.MangaList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.Search;
using PaperMalKing.UpdatesProviders.Base.Search;
using User = PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.User;

namespace PaperMalKing.MyAnimeList.UpdateProvider;

[SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1101:Prefix local calls with this", Justification = "False positive")]
internal static class MalMediaEmbeds
{
	private const int EmbedDescriptionLimit = 4096;
	private const int DescriptionTextLimit = 500;
	private const int TitleLimit = 256;

	private static readonly Color NotQuiteBlack = new(0x23272A);

	private static readonly EmbedFooterProperties MalUpdateFooter = new()
	{
		IconUrl = Constants.FavIcon,
		Text = Constants.Name,
	};

	private static readonly Color[] Colors =
	[
		NotQuiteBlack, Constants.MalGreen, Constants.MalBlue, Constants.MalYellow, Constants.MalRed, Constants.MalGrey,
	];

	public static EmbedProperties WithMalUpdateProviderFooter(this EmbedProperties builder)
	{
		builder.Footer = MalUpdateFooter;
		return builder;
	}

	[SuppressMessage("Major Code Smell", "S103:Lines should not be too long", Justification = "Ok here")]
	public static async Task<EmbedProperties> ToDiscordEmbedBuilderAsync<TLe, TNode, TStatus, TMediaType, TNodeStatus, TListStatus>(
		this TLe listEntry, User user, IMyAnimeListEnrichment enrichment, MalUser dbUser, CancellationToken cancellationToken)
		where TLe : BaseListEntry<TNode, TStatus, TMediaType, TNodeStatus, TListStatus>
		where TNode : BaseListEntryNode<TMediaType, TNodeStatus>
		where TStatus : BaseListEntryStatus<TListStatus>
		where TMediaType : unmanaged, Enum
		where TNodeStatus : unmanaged, Enum
		where TListStatus : unmanaged, Enum
	{
		static string SubEntriesProgress(ulong progressedValue, uint totalValue, bool isInPlans, string ending) =>
			progressedValue switch
			{
				0ul when totalValue == 0u => "",
				_ when progressedValue == totalValue || (isInPlans && progressedValue == 0ul) => $"{totalValue} {ending}",
				_ when totalValue == 0u => $"{progressedValue}/? {ending}",
				_ => $"{progressedValue}/{totalValue} {ending}",
			};

		static string TitleMediaTypeString(string title, string mediaType, MalUserFeatures features) =>
			title.EndsWith(mediaType, StringComparison.OrdinalIgnoreCase) || title.EndsWith($"({mediaType})", StringComparison.OrdinalIgnoreCase) || !features.HasFlag(MalUserFeatures.MediaFormat)
				? title
				: $"{title} ({mediaType})";

		var features = dbUser.Features;
		var eb = new EmbedProperties().WithAuthor(new EmbedAuthorProperties { Name = user.Username, Url = user.ProfileUrl, IconUrl = user.AvatarUrl }).WithTimestamp(listEntry.Status.UpdatedAt);
		AddThumbnail(eb, listEntry.Node.Picture);
		if (listEntry.Status.Score != 0)
		{
			eb.AddFieldIfPresent("Score", listEntry.Status.Score.ToString(NumberFormatInfo.InvariantInfo), inline: true);
		}

		string userProgressText;
		switch (listEntry)
		{
			case AnimeListEntry ale:
				{
					var progress = ale.Status.Status.Humanize(LetterCasing.Sentence);
					var episodeProgress = SubEntriesProgress(ale.Status.EpisodesWatched, ale.Node.Episodes, ale.Status.Status == AnimeListStatus.PlanToWatch, "ep.");
					userProgressText = episodeProgress is [] ? progress : $"{progress} - {episodeProgress}";
					break;
				}

			case MangaListEntry mle:
				{
					var progress = mle.Status.Status.Humanize(LetterCasing.Sentence);
					var chapterProgress = SubEntriesProgress(mle.Status.ChaptersRead, mle.Node.TotalChapters, mle.Status.Status == MangaListStatus.PlanToRead, "ch. ");
					var volumeProgress =
						SubEntriesProgress(mle.Status.VolumesRead, mle.Node.TotalVolumes, mle.Status.Status == MangaListStatus.PlanToRead, "v.");

					userProgressText = string.IsNullOrWhiteSpace(volumeProgress) || !string.IsNullOrWhiteSpace(chapterProgress)
						? $"{progress} - {chapterProgress}{volumeProgress}"
						: progress;
					break;
				}

			default:
				{
					throw new UnreachableException("We shouldnt have any other entry type other than Anime and Manga");
				}
		}

		eb.AddFieldIfPresent("Progress", userProgressText, inline: true);

		if (listEntry.Status.ReprogressTimes > 0)
		{
			eb.AddField($"{(listEntry is AnimeListEntry ? "Rewatch" : "Reread")} times", listEntry.Status.ReprogressTimes.ToString(NumberFormatInfo.InvariantInfo));
		}

		var shortTitle = TitleMediaTypeString(listEntry.Node.Title, listEntry.Node.MediaType.Humanize(), features);
		string title;
		if (features.HasFlag(MalUserFeatures.MediaStatus))
		{
			var entryStatus = listEntry switch
			{
				AnimeListEntry animeListEntry => animeListEntry.Node.Status.Humanize(LetterCasing.Sentence),
				MangaListEntry mangaListEntry => mangaListEntry.Node.Status.Humanize(LetterCasing.Sentence),
			};
			title = $"{shortTitle} [{entryStatus}]";
		}
		else
		{
			title = shortTitle;
		}

		const int discordTitleLimit = 256;

		if (title.Length <= discordTitleLimit)
		{
			eb.Url = listEntry.Node.Url;
			eb.Title = title;
		}
		else
		{
			eb.Description = DiscordHelpers.MaskedUrl(title, listEntry.Node.Url);
		}

		var mediaInfo = features.HasAnyFlag(MalUserFeatures.Demographic, MalUserFeatures.Themes)
			? listEntry switch { MangaListEntry => await enrichment.GetMangaDetailsAsync(listEntry.Node.Id, cancellationToken), AnimeListEntry => await enrichment.GetAnimeDetailsAsync(listEntry.Node.Id, cancellationToken), }
			: MediaInfo.Empty;

		if (features.HasFlag(MalUserFeatures.Tags) && listEntry.Status.Tags is not null and not [])
		{
			var joinedTags = listEntry.Status.Tags.JoinToString();
			if (!string.IsNullOrWhiteSpace(joinedTags))
			{
				AddAsFieldOrTruncateToDescription(eb, "Tags", joinedTags);
			}
		}

		if (features.HasFlag(MalUserFeatures.Comments) && !string.IsNullOrWhiteSpace(listEntry.Status.Comments))
		{
			AddAsFieldOrTruncateToDescription(eb, "Comments", listEntry.Status.Comments);
		}

		AddGenres(eb, listEntry.Node.Genres, features);
		AddThemes(eb, mediaInfo, features);
		AddDemographic(eb, mediaInfo, features);

		if (features.HasFlag(MalUserFeatures.Synopsis) && !string.IsNullOrWhiteSpace(listEntry.Node.Synopsis))
		{
			var index = listEntry.Node.Synopsis.IndexOf('\n', StringComparison.InvariantCulture);
			var text = listEntry.Node.Synopsis;
			if (index > 0)
			{
				text = text[..index];
			}

			if (!string.IsNullOrWhiteSpace(text))
			{
				AddAsFieldOrTruncateToDescription(eb, "Synopsis", text, inline: false);
			}
		}

		if (features.HasFlag(MalUserFeatures.Dates) && (listEntry.Status.StartDate is not null || listEntry.Status.FinishDate is not null))
		{
			var isStartNull = listEntry.Status.StartDate is null;
			var isFinishNull = listEntry.Status.FinishDate is null;
			var fieldTitle = (isStartNull, isFinishNull) switch
			{
				(false, false) => "Start Date - Finish Date",
				(false, true) => "Start Date",
				(true, false) => "Finish Date",
				_ => throw new UnreachableException(),
			};
			const string format = "dd/MM/yyyy";
			var value = (isStartNull, isFinishNull) switch
			{
#pragma warning disable S103
				// Split this 202 characters long line
				(false, false) => $"{listEntry.Status.StartDate!.Value.ToString(format, DateTimeFormatInfo.InvariantInfo)} - {listEntry.Status.FinishDate!.Value.ToString(format, DateTimeFormatInfo.InvariantInfo)}",
#pragma warning restore
				(false, true) => listEntry.Status.StartDate!.Value.ToString(format, DateTimeFormatInfo.InvariantInfo),
				(true, false) => listEntry.Status.FinishDate!.Value.ToString(format, DateTimeFormatInfo.InvariantInfo),
				_ => throw new UnreachableException(),
			};

			eb.AddFieldIfPresent(fieldTitle, value);
		}

		AddStudios(eb, (listEntry as AnimeListEntry)?.Node.Studios, features);

		if (features.HasFlag(MalUserFeatures.Seiyu) && listEntry is AnimeListEntry)
		{
			var seiyu = await enrichment.GetAnimeSeiyuAsync(listEntry.Node.Id, cancellationToken);
			AddSeiyu(eb, seiyu, features);
		}

		AddAuthors(eb, (listEntry as MangaListEntry)?.Node.Authors, features);

		var updateType = listEntry switch
		{
			MangaListEntry m => m.Status.Status switch
			{
				_ when m.Status.IsRereading => MalUpdateType.RereadingManga,
				MangaListStatus.OnHold => MalUpdateType.OnHoldManga,
				MangaListStatus.Reading => MalUpdateType.Reading,
				MangaListStatus.Dropped => MalUpdateType.DroppedManga,
				MangaListStatus.PlanToRead => MalUpdateType.PlanToRead,
				MangaListStatus.Completed => MalUpdateType.CompletedManga,
				_ => throw new ArgumentOutOfRangeException(nameof(listEntry), "Invalid status"),
			},

			AnimeListEntry a => a.Status.Status switch
			{
				_ when a.Status.IsRewatching => MalUpdateType.RewatchingAnime,
				AnimeListStatus.OnHold => MalUpdateType.OnHoldManga,
				AnimeListStatus.Watching => MalUpdateType.Watching,
				AnimeListStatus.Dropped => MalUpdateType.DroppedAnime,
				AnimeListStatus.PlanToWatch => MalUpdateType.PlanToWatch,
				AnimeListStatus.Completed => MalUpdateType.CompletedAnime,
				_ => throw new ArgumentOutOfRangeException(nameof(listEntry), "Invalid status"),
			},
		};

		var storedColor = dbUser.Colors.Find(c => c.UpdateType == (byte)updateType);

		var color = Colors[listEntry.Status.GetStatusAsUnderlyingType()];

		if (storedColor is not null)
		{
			color = new(storedColor.ColorValue);
		}

		eb.WithColor(color);
		return eb;
	}

	public static Task<EmbedProperties> BuildAsync(
		BaseSearchResult result,
		MalUserFeatures features,
		IMyAnimeListEnrichment enrichment,
		string requesterDisplayName,
		string? avatarUrl,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(result);
		ArgumentNullException.ThrowIfNull(enrichment);
		return BuildCoreAsync(result, features, enrichment, requesterDisplayName, avatarUrl, cancellationToken);
	}

	private static async Task<EmbedProperties> BuildCoreAsync(
		BaseSearchResult result,
		MalUserFeatures features,
		IMyAnimeListEnrichment enrichment,
		string requesterDisplayName,
		string? avatarUrl,
		CancellationToken cancellationToken)
	{
		var builder = Build(result, features, requesterDisplayName, avatarUrl);

		var isAnime = result is AnimeSearchResult;
		if (features.HasAnyFlag(MalUserFeatures.Themes, MalUserFeatures.Demographic))
		{
			var mediaInfo = isAnime
				? await enrichment.GetAnimeDetailsAsync(result.Id, cancellationToken).ConfigureAwait(false)
				: await enrichment.GetMangaDetailsAsync(result.Id, cancellationToken).ConfigureAwait(false);
			AddThemes(builder, mediaInfo, features);
			AddDemographic(builder, mediaInfo, features);
		}

		if (isAnime && features.HasFlag(MalUserFeatures.Seiyu))
		{
			var seiyu = await enrichment.GetAnimeSeiyuAsync(result.Id, cancellationToken).ConfigureAwait(false);
			AddSeiyu(builder, seiyu, features);
		}

		return builder;
	}

	public static EmbedProperties Build(
		BaseSearchResult result,
		MalUserFeatures features,
		string requesterDisplayName,
		string? avatarUrl)
	{
		ArgumentNullException.ThrowIfNull(result);
		var details = result switch
		{
			AnimeSearchResult anime => new SearchMediaDetails("anime", HumanizeKnown(anime.MediaType), SeasonOf(anime.StartSeason), anime.Studios, Mangakas: null),
			MangaSearchResult manga => new SearchMediaDetails("manga", HumanizeKnown(manga.MediaType), Season: null, Studios: null, manga.Authors),
		};

		return Build(result, details, features, requesterDisplayName, avatarUrl);
	}

	private static string? HumanizeKnown<TEnum>(TEnum value)
		where TEnum : unmanaged, Enum =>
		EqualityComparer<TEnum>.Default.Equals(value, default) ? null : value.Humanize(LetterCasing.Sentence);

	private static string? SeasonOf(AnimeStartSeason? startSeason) =>
		startSeason is { Season: not AnimeSeason.Unknown, Year: not 0U }
			? $"{startSeason.Season.Humanize(LetterCasing.Sentence)} {startSeason.Year.ToString(CultureInfo.InvariantCulture)}"
			: null;

	internal static string? StatusOf(BaseSearchResult? result, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.MediaStatus))
		{
			return null;
		}

		return result switch
		{
			null => null,
			AnimeSearchResult anime => anime.Status is AnimeAiringStatus.Unknown ? null : anime.Status.Humanize(LetterCasing.Sentence),
			MangaSearchResult manga => manga.Status is MangaPublishingStatus.Unknown ? null : manga.Status.Humanize(LetterCasing.Sentence),
		};
	}

	internal static void AddStatus(EmbedProperties eb, BaseSearchResult? result, MalUserFeatures features)
	{
		eb.AddFieldIfPresent("Status", StatusOf(result, features), inline: true);
	}

	internal static void AddScore(EmbedProperties eb, BaseSearchResult? result)
	{
		eb.AddFieldIfPresent("Community score", result?.Mean?.ToString("0.##", CultureInfo.InvariantCulture), inline: true);
	}

	internal static void AddTotal(EmbedProperties eb, BaseSearchResult? result)
	{
		var total = result switch
		{
			null => null,
			AnimeSearchResult anime => anime.Episodes == 0U ? null : $"{anime.Episodes.ToString(CultureInfo.InvariantCulture)} ep.",
			MangaSearchResult manga => FormatMangaTotal(manga),
		};

		eb.AddFieldIfPresent("Total", total, inline: true);
	}

	private static string? FormatMangaTotal(MangaSearchResult manga)
	{
		var totals = new List<string>(2);
		if (manga.Chapters != 0U)
		{
			totals.Add($"{manga.Chapters.ToString(CultureInfo.InvariantCulture)} ch");
		}

		if (manga.Volumes != 0U)
		{
			totals.Add($"{manga.Volumes.ToString(CultureInfo.InvariantCulture)} v.");
		}

		return totals.Count == 0 ? null : string.Join(", ", totals);
	}

	private static EmbedProperties Build(
		BaseSearchResult result,
		SearchMediaDetails details,
		MalUserFeatures features,
		string requesterDisplayName,
		string? avatarUrl)
	{
		var mediaUrl = $"https://myanimelist.net/{details.MediaPath}/{result.Id.ToString(CultureInfo.InvariantCulture)}";
		var builder = new EmbedProperties()
			.WithColor(Constants.MalBlue)
			.WithMalUpdateProviderFooter();
		builder.WithRequestedByAuthor(requesterDisplayName, avatarUrl);

		if (result.PrimaryTitle.Length <= TitleLimit)
		{
			builder.WithTitle(result.PrimaryTitle).WithUrl(mediaUrl);
			if (features.HasFlag(MalUserFeatures.Synopsis))
			{
				var synopsis = result.Synopsis.RemoveSourceTail().Trim().Truncate(DescriptionTextLimit);
				if (!string.IsNullOrWhiteSpace(synopsis))
				{
					builder.WithDescription(synopsis);
				}
			}
		}
		else
		{
			var linkedTitle = DiscordHelpers.MaskedUrl(result.PrimaryTitle, mediaUrl);
			if (linkedTitle.Length > EmbedDescriptionLimit)
			{
				throw new ArgumentException("The linked Primary Title exceeds Discord's description limit.", nameof(result));
			}

			builder.WithDescription(linkedTitle);
		}

		AddThumbnail(builder, result.Picture);

		builder.AddFieldIfPresent("Type", features.HasFlag(MalUserFeatures.MediaFormat) ? details.MediaType : null, inline: true);
		AddStatus(builder, result, features);
		AddScore(builder, result);
		AddTotal(builder, result);
		builder.AddFieldIfPresent("Season", details.Season, inline: true);
		builder.AddFieldIfPresent("Members", result.ListUserCount.ToString("N0", CultureInfo.InvariantCulture), inline: true);

		AddStudios(builder, details.Studios, features);
		AddAuthors(builder, details.Mangakas, features);
		AddGenres(builder, result.Genres, features);

		return builder;
	}

	internal static void AddThumbnail(EmbedProperties eb, string? imageUrl) => AddThumbnail(eb, picture: null, imageUrl);

	internal static void AddThumbnail(EmbedProperties eb, Picture? picture, string? fallbackUrl = null)
	{
		var thumbnailUrl = FirstValidUrl(picture?.Large, picture?.Medium, fallbackUrl);
		if (thumbnailUrl is not null)
		{
			eb.WithThumbnail(thumbnailUrl);
		}
	}

	internal static void AddDescription(EmbedProperties eb, string fieldName, string? description, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Synopsis) || string.IsNullOrWhiteSpace(description))
		{
			return;
		}

		var text = description.RemoveSourceTail().Trim().Truncate(DescriptionTextLimit);
		if (!string.IsNullOrWhiteSpace(text))
		{
			AddAsFieldOrTruncateToDescription(eb, fieldName, text, inline: false);
		}
	}

	internal static void AddGenres(EmbedProperties eb, IReadOnlyList<Genre>? genres, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Genres) || genres is not { Count: > 0 })
		{
			return;
		}

		var value = genres.Select(static x => x.Name).Where(static name => !string.IsNullOrWhiteSpace(name)).Take(7).Select(static name => name.ToFirstCharUpperCase())
						  .JoinToString();
		if (!string.IsNullOrWhiteSpace(value))
		{
			AddAsFieldOrTruncateToDescription(eb, "Genres", value);
		}
	}

	internal static void AddStudios(EmbedProperties eb, IReadOnlyList<Studio>? studios, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Studio) || studios is not { Count: > 0 })
		{
			return;
		}

		var value = studios.Take(3).Select(static s => DiscordHelpers.MaskedUrl(s.Name, s.Url)).JoinToString();
		if (!string.IsNullOrWhiteSpace(value))
		{
			AddAsFieldOrTruncateToDescription(eb, "Studios", value);
		}
	}

	internal static void AddAuthors(EmbedProperties eb, IReadOnlyList<Author>? authors, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Mangakas) || authors is not { Count: > 0 })
		{
			return;
		}

		var value = authors.Take(7).Select(static author =>
		{
			var person = author.Person;
			var name = $"{(!string.IsNullOrWhiteSpace(person.LastName) ? $"{person.LastName}, {person.FirstName}" : person.FirstName)} ({author.Role})";

			return DiscordHelpers.MaskedUrl(name, person.Url);
		}).JoinToString();
		if (!string.IsNullOrWhiteSpace(value))
		{
			AddAsFieldOrTruncateToDescription(eb, "Authors", value);
		}
	}

	internal static void AddSeiyu(EmbedProperties eb, IReadOnlyList<SeyuInfo> seiyu, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Seiyu) || seiyu is not { Count: > 0 })
		{
			return;
		}

		var value = seiyu.Take(7).Select(static info => DiscordHelpers.MaskedUrl(info.Name, info.Url)).JoinToString();
		if (!string.IsNullOrWhiteSpace(value))
		{
			AddAsFieldOrTruncateToDescription(eb, "Seiyu", value);
		}
	}

	internal static void AddThemes(EmbedProperties eb, MediaInfo mediaInfo, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Themes) || mediaInfo.Themes is [])
		{
			return;
		}

		var value = mediaInfo.Themes.Take(7).JoinToString();
		if (!string.IsNullOrWhiteSpace(value))
		{
			AddAsFieldOrTruncateToDescription(eb, "Themes", value);
		}
	}

	internal static void AddDemographic(EmbedProperties eb, MediaInfo mediaInfo, MalUserFeatures features)
	{
		if (!features.HasFlag(MalUserFeatures.Demographic) || mediaInfo.Demographic is [])
		{
			return;
		}

		var value = mediaInfo.Demographic.Take(3).JoinToString();
		if (!string.IsNullOrWhiteSpace(value))
		{
			AddAsFieldOrTruncateToDescription(eb, "Demographic", value);
		}
	}

	private static void AddAsFieldOrTruncateToDescription(EmbedProperties eb, string fieldName, string fieldValue, bool inline = true)
	{
		const int nonTruncatableFieldLimit = 1024;
		if (fieldValue.Length <= nonTruncatableFieldLimit)
		{
			eb.AddField(fieldName, fieldValue, inline);
		}
		else
		{
			var l = eb.Description?.Length ?? 0;
			var descToAdd = $"{fieldName}\n{fieldValue}".Truncate(2048 - l - 1, Truncator.FixedNumberOfCharacters);

			if (string.IsNullOrWhiteSpace(eb.Description))
			{
				eb.WithDescription(descToAdd);
			}
			else
			{
				eb.Description += $"{'\n'}{descToAdd}";
			}
		}
	}

	private static string? FirstValidUrl(params ReadOnlySpan<string?> urls)
	{
		foreach (var url in urls)
		{
			if (IsValidUrl(url))
			{
				return url;
			}
		}

		return null;
	}

	private static bool IsValidUrl([NotNullWhen(true)] string? url)
	{
		const int urlLimit = 2048;
		return !string.IsNullOrWhiteSpace(url) && url.Length <= urlLimit;
	}

	private sealed record SearchMediaDetails(
		string MediaPath,
		string? MediaType,
		string? Season,
		IReadOnlyList<Studio>? Studios,
		IReadOnlyList<Author>? Mangakas);
}
