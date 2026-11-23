// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using PaperMalKing.Database.Models.MyAnimeList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.AnimeList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.MangaList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.Search;
using PaperMalKing.UpdatesProviders.Base.Search;
using Polly.RateLimiting;

namespace PaperMalKing.MyAnimeList.UpdateProvider.Search;

internal sealed class MalSearchService(IMyAnimeListClient _client, SearchOrchestrator _orchestrator)
	: MediaSearchServiceBase(_orchestrator, new("MyAnimeList", "mal"), MinimumQueryTextElements)
{
	private const int MinimumQueryTextElements = 3;

	public Task SearchAnimeAsync(ISearchInvocation invocation, string query, AnimeMediaType? mediaType, CancellationToken cancellationToken)
		=> this.RunSearchAsync(invocation, query, PickerMediaKind.Anime, SearchTypeFilter.From(mediaType), cancellationToken);

	public Task SearchMangaAsync(ISearchInvocation invocation, string query, MangaMediaType? mediaType, CancellationToken cancellationToken)
		=> this.RunSearchAsync(invocation, query, PickerMediaKind.Manga, SearchTypeFilter.From(mediaType), cancellationToken);

	public override async Task<SearchEvaluation> EvaluateAsync(SearchRequest request, CancellationToken cancellationToken)
	{
		if (request.MediaKind == PickerMediaKind.Manga)
		{
			var mangaResults = await _client.SearchMangaAsync(request.RawQuery, request.IncludeNsfw, cancellationToken).ConfigureAwait(false);
			return this.Evaluate(request, mangaResults, static result => result.MediaType);
		}

		var animeResults = await _client.SearchAnimeAsync(request.RawQuery, request.IncludeNsfw, cancellationToken).ConfigureAwait(false);
		return this.Evaluate(request, animeResults, static result => result.MediaType);
	}

	public override SearchFailure Classify(Exception exception)
	{
		if (exception is HttpRequestException { StatusCode: HttpStatusCode.Forbidden })
		{
			return new(SearchMessages.Busy(this.Identity.DisplayName), static logger => logger.OfficialApiForbidden());
		}

		if (exception is RateLimiterRejectedException)
		{
			return new(SearchMessages.Busy(this.Identity.DisplayName), static logger => logger.RateLimiterQueueRejected());
		}

		return new(SearchMessages.Failed(this.Identity.DisplayName), logger => logger.SearchFailed(exception));
	}

	private SearchEvaluation Evaluate<TResult, TMediaType>(SearchRequest request, IEnumerable<TResult> results, Func<TResult, TMediaType> mediaTypeOf)
		where TResult : BaseSearchResult
		where TMediaType : struct, Enum
	{
		var features = MalUserFeatures.SearchDefault;
		var typeFilter = request.Filter?.As<TMediaType>();
		var candidates = results.Select(result => MalMediaCandidate.Create(
			result,
			typeFilter is not { } filter || EqualityComparer<TMediaType>.Default.Equals(mediaTypeOf(result), filter),
			(context, ct) => MalMediaEmbeds.BuildAsync(result, features, _client, context.RequesterDisplayName, context.RequesterAvatarUrl, ct)));
		return SearchEvaluator.Evaluate(request.QueryKey, candidates, applyTypeFilter: typeFilter.HasValue);
	}
}
