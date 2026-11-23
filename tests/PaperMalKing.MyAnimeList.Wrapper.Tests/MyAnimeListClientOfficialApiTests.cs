// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.MyAnimeList.Wrapper.Abstractions;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.AnimeList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.MangaList;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Types;

namespace PaperMalKing.MyAnimeList.Wrapper.Tests;

public sealed class MyAnimeListClientOfficialApiTests
{
	[Test]
	public async Task GetAnimeByIdRequestsTheAnimeAndDeserializesIt()
	{
		const uint expectedId = 1535U;
		const uint expectedEpisodes = 37U;
		HttpRequestMessage? capturedRequest = null;
		using var handler = new FakeHttpMessageHandler(request =>
		{
			capturedRequest = request;
			return MyAnimeListClientScope.JsonResponse(
				"{\"id\":1535,\"title\":\"Death Note\",\"media_type\":\"tv\",\"status\":\"finished_airing\"," +
				"\"num_episodes\":37,\"num_list_users\":4000000}");
		});
		using var scope = new MyAnimeListClientScope(handler);
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		var result = await scope.Client.GetAnimeByIdAsync(expectedId, cancellationToken);

		await Assert.That(capturedRequest).IsNotNull();
		var uri = capturedRequest!.RequestUri!;
		await Assert.That(uri.AbsolutePath).IsEqualTo("/v2/anime/1535");
		await Assert.That(MyAnimeListClientScope.GetFields(uri)).Contains("num_episodes");
		await Assert.That(result).IsNotNull();
		await Assert.That(result!.Id).IsEqualTo(expectedId);
		await Assert.That(result.PrimaryTitle).IsEqualTo("Death Note");
		await Assert.That(result.MediaType).IsEqualTo(AnimeMediaType.TV);
		await Assert.That(result.Status).IsEqualTo(AnimeAiringStatus.FinishedAiring);
		await Assert.That(result.Episodes).IsEqualTo(expectedEpisodes);
	}

	[Test]
	public async Task GetMangaByIdRequestsTheMangaAndDeserializesIt()
	{
		const uint expectedId = 13U;
		const uint expectedChapters = 1100U;
		HttpRequestMessage? capturedRequest = null;
		using var handler = new FakeHttpMessageHandler(request =>
		{
			capturedRequest = request;
			return MyAnimeListClientScope.JsonResponse(
				"{\"id\":13,\"title\":\"One Piece\",\"media_type\":\"manga\",\"status\":\"currently_publishing\"," +
				"\"num_chapters\":1100,\"num_volumes\":0,\"num_list_users\":900000}");
		});
		using var scope = new MyAnimeListClientScope(handler);
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		var result = await scope.Client.GetMangaByIdAsync(expectedId, cancellationToken);

		await Assert.That(capturedRequest).IsNotNull();
		var uri = capturedRequest!.RequestUri!;
		await Assert.That(uri.AbsolutePath).IsEqualTo("/v2/manga/13");
		await Assert.That(MyAnimeListClientScope.GetFields(uri)).Contains("num_chapters");
		await Assert.That(result).IsNotNull();
		await Assert.That(result!.Id).IsEqualTo(expectedId);
		await Assert.That(result.PrimaryTitle).IsEqualTo("One Piece");
		await Assert.That(result.MediaType).IsEqualTo(MangaMediaType.Manga);
		await Assert.That(result.Status).IsEqualTo(MangaPublishingStatus.CurrentlyPublishing);
		await Assert.That(result.Chapters).IsEqualTo(expectedChapters);
	}

	[Test]
	public async Task GetLatestAnimeListUpdatesRequestsTheAnimeListAndDeserializesIt()
	{
		const uint expectedId = 21U;
		const ulong expectedWatched = 12UL;
		const byte expectedScore = 9;
		HttpRequestMessage? capturedRequest = null;
		using var handler = new FakeHttpMessageHandler(request =>
		{
			capturedRequest = request;
			return MyAnimeListClientScope.JsonResponse(
				"{\"data\":[{\"node\":{\"id\":21,\"title\":\"One Piece\",\"media_type\":\"tv\",\"status\":\"currently_airing\"," +
				"\"num_episodes\":0},\"list_status\":{\"status\":\"watching\",\"score\":9,\"num_episodes_watched\":12," +
				"\"is_rewatching\":false,\"num_times_rewatched\":0,\"updated_at\":\"2026-01-02T03:04:05+00:00\"}}]}");
		});
		using var scope = new MyAnimeListClientScope(handler);
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		var entries = await scope.Client
			.GetLatestListUpdatesAsync<AnimeListEntry, AnimeListType, AnimeFieldsToRequest, AnimeListEntryNode, AnimeListEntryStatus, AnimeMediaType,
				AnimeAiringStatus, AnimeListStatus>("some user", AnimeFieldsToRequest.Genres, cancellationToken);

		await Assert.That(capturedRequest).IsNotNull();
		var uri = capturedRequest!.RequestUri!;
		await Assert.That(uri.AbsolutePath).IsEqualTo("/v2/users/some+user/animelist");
		await Assert.That(uri.Query).Contains("sort=list_updated_at");
		var entry = entries.Single();
		await Assert.That(entry.Node.Id).IsEqualTo(expectedId);
		await Assert.That(entry.Node.Status).IsEqualTo(AnimeAiringStatus.CurrentlyAiring);
		await Assert.That(entry.Status.Status).IsEqualTo(AnimeListStatus.Watching);
		await Assert.That(entry.Status.Score).IsEqualTo(expectedScore);
		await Assert.That(entry.Status.EpisodesWatched).IsEqualTo(expectedWatched);
		await Assert.That(entry.Status.UpdatedAt).IsEqualTo(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
	}

	[Test]
	public async Task GetLatestMangaListUpdatesRequestsTheMangaListAndDeserializesIt()
	{
		const uint expectedId = 2U;
		const ulong expectedChaptersRead = 300UL;
		const ulong expectedVolumesRead = 35UL;
		HttpRequestMessage? capturedRequest = null;
		using var handler = new FakeHttpMessageHandler(request =>
		{
			capturedRequest = request;
			return MyAnimeListClientScope.JsonResponse(
				"{\"data\":[{\"node\":{\"id\":2,\"title\":\"Berserk\",\"media_type\":\"manga\",\"status\":\"on_hiatus\"," +
				"\"num_volumes\":43,\"num_chapters\":380},\"list_status\":{\"status\":\"reading\",\"score\":10," +
				"\"num_volumes_read\":35,\"num_chapters_read\":300,\"is_rereading\":false,\"num_times_reread\":0," +
				"\"updated_at\":\"2026-03-04T05:06:07+00:00\"}}]}");
		});
		using var scope = new MyAnimeListClientScope(handler);
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;

		var entries = await scope.Client
			.GetLatestListUpdatesAsync<MangaListEntry, MangaListType, MangaFieldsToRequest, MangaListEntryNode, MangaListEntryStatus, MangaMediaType,
				MangaPublishingStatus, MangaListStatus>("guts", MangaFieldsToRequest.Authors, cancellationToken);

		await Assert.That(capturedRequest).IsNotNull();
		var uri = capturedRequest!.RequestUri!;
		await Assert.That(uri.AbsolutePath).IsEqualTo("/v2/users/guts/mangalist");
		await Assert.That(uri.Query).Contains("sort=list_updated_at");
		var entry = entries.Single();
		await Assert.That(entry.Node.Id).IsEqualTo(expectedId);
		await Assert.That(entry.Node.Status).IsEqualTo(MangaPublishingStatus.OnHiatus);
		await Assert.That(entry.Status.Status).IsEqualTo(MangaListStatus.Reading);
		await Assert.That(entry.Status.ChaptersRead).IsEqualTo(expectedChaptersRead);
		await Assert.That(entry.Status.VolumesRead).IsEqualTo(expectedVolumesRead);
	}
}
