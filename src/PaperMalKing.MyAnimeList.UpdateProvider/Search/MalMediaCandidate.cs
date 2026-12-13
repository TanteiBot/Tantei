// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using DSharpPlus.Entities;
using Humanizer;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.Search;
using PaperMalKing.UpdatesProviders.Base.Search;

namespace PaperMalKing.MyAnimeList.UpdateProvider.Search;

internal static class MalMediaCandidate
{
	public static SearchCandidate Create(
		BaseSearchResult result,
		bool passesTypeFilter,
		Func<PickerSearchContext, CancellationToken, Task<DiscordEmbedBuilder>> buildEmbed)
	{
		ArgumentNullException.ThrowIfNull(result);
		ArgumentNullException.ThrowIfNull(buildEmbed);
		var matchTitles = new List<(string? Title, MatchRank Rank)>((result.AlternativeTitles?.Synonyms?.Count ?? 0) + 3)
		{
			(result.PrimaryTitle, MatchRank.Primary),
		};
		if (result.AlternativeTitles?.Synonyms is { } synonyms)
		{
			foreach (var synonym in synonyms)
			{
				matchTitles.Add((synonym, MatchRank.Synonym));
			}
		}

		matchTitles.Add((result.AlternativeTitles?.Japanese, MatchRank.Native));
		matchTitles.Add((result.AlternativeTitles?.English, MatchRank.English));

		return new(
			result.Id,
			result.ListUserCount,
			result.PrimaryTitle,
			matchTitles,
			DescribeOption(result),
			buildEmbed,
			passesTypeFilter);
	}

	private static string DescribeOption(BaseSearchResult result)
	{
		var mediaType = result switch
		{
			AnimeSearchResult anime => anime.MediaType.Humanize(LetterCasing.Sentence),
			MangaSearchResult manga => manga.MediaType.Humanize(LetterCasing.Sentence),
		};
		var year = result.StartDate?.Year is { } startYear ? startYear.ToString(CultureInfo.InvariantCulture) : null;
		var score = result.Mean is { } mean ? $"★ {mean.ToString("0.##", CultureInfo.InvariantCulture)}" : null;
		var members = $"{SearchPresentation.AbbreviateCount(result.ListUserCount)} members";
		return SearchPresentation.ComposeOptionDescription([mediaType, year, score, members]);
	}
}
