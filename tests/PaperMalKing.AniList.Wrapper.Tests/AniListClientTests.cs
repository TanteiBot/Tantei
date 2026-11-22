// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using System.Text.Json;
using GraphQL.Client.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PaperMalKing.AniList.Wrapper.Abstractions.Models;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.AniList.Wrapper.GraphQL;

namespace PaperMalKing.AniList.Wrapper.Tests;

public sealed class AniListClientTests
{
	private const uint UserId = 42;
	private const string Username = "N0D4N";
	private const byte Page = 3;
	private const long ActivitiesTimeStamp = 1_700_000_000L;
	private const ushort PerChunk = 25;
	private const ushort Chunk = 4;
	private const uint FavouriteAnimeId = 5;
	private const uint StudioId = 30;
	private const uint MediaId = 21;
	private const ushort Volumes = 18;

	[Test]
	public async Task GetInitialUserInfoSendsUsernameAndPageAndReadsFavourites()
	{
		using var harness = new Harness("""
			{"data":{"User":{"id":42,"name":"N0D4N","siteUrl":"https://anilist.co/user/N0D4N",
			"favourites":{"anime":{"pageInfo":{"hasNextPage":true},"values":[{"id":5}]}}}}}
			""");

		var response = await harness.Client.GetInitialUserInfoAsync(Username, Page);

		await Assert.That(harness.Variables.GetProperty("username").GetString()).IsEqualTo(Username);
		await Assert.That(harness.Variables.GetProperty("favouritePage").GetByte()).IsEqualTo(Page);
		await Assert.That(response.User.Id).IsEqualTo(UserId);
		await Assert.That(response.User.Name).IsEqualTo(Username);
		await Assert.That(response.User.Favourites.HasNextPage).IsTrue();
		var favourite = response.User.Favourites.AllFavourites.Single();
		await Assert.That(favourite.Id).IsEqualTo(FavouriteAnimeId);
		await Assert.That(favourite.Type).IsEqualTo(FavouriteType.Anime);
	}

	[Test]
	public async Task CheckForUpdatesSendsPagingVariablesAndReadsUser()
	{
		using var harness = new Harness("""{"data":{"User":{"id":42,"siteUrl":"https://anilist.co/user/42"}}}""");

		var response = await harness.Client.CheckForUpdatesAsync(UserId, Page, ActivitiesTimeStamp, PerChunk, Chunk, RequestOptions.AnimeList,
			CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("userId").GetUInt32()).IsEqualTo(UserId);
		await Assert.That(harness.Variables.GetProperty("page").GetByte()).IsEqualTo(Page);
		await Assert.That(harness.Variables.GetProperty("activitiesFilterTimeStamp").GetInt64()).IsEqualTo(ActivitiesTimeStamp);
		await Assert.That(harness.Variables.GetProperty("perChunk").GetUInt16()).IsEqualTo(PerChunk);
		await Assert.That(harness.Variables.GetProperty("chunk").GetUInt16()).IsEqualTo(Chunk);
		await Assert.That(response.User.Id).IsEqualTo(UserId);
		await Assert.That(response.User.Url).IsEqualTo($"https://anilist.co/user/{UserId}");
		await Assert.That(response.HasNextPage).IsFalse();
	}

	[Test]
	public async Task FavouritesInfoSendsIdArraysAndReadsStudios()
	{
		using var harness = new Harness("""
			{"data":{"Studios":{"pageInfo":{"hasNextPage":false},"values":[{"id":30,"name":"Kyoto Animation","siteUrl":"https://anilist.co/studio/30"}]}}}
			""");

		var response = await harness.Client.FavouritesInfoAsync(Page, [FavouriteAnimeId], [MediaId], [], [UserId, MediaId], [StudioId], RequestOptions.All,
			CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("page").GetByte()).IsEqualTo(Page);
		await Assert.That(Ids(harness.Variables, "animeIds")).IsEqualTo($"{FavouriteAnimeId}");
		await Assert.That(Ids(harness.Variables, "mangaIds")).IsEqualTo($"{MediaId}");
		await Assert.That(Ids(harness.Variables, "charIds")).IsEqualTo("");
		await Assert.That(Ids(harness.Variables, "staffIds")).IsEqualTo($"{UserId},{MediaId}");
		await Assert.That(Ids(harness.Variables, "studioIds")).IsEqualTo($"{StudioId}");
		var studio = response.Studios.Values.Single();
		await Assert.That(studio.Id).IsEqualTo(StudioId);
		await Assert.That(studio.Name).IsEqualTo("Kyoto Animation");
		await Assert.That(response.Anime.Values).IsEmpty();
	}

	[Test]
	public async Task SearchMediaSendsQueryTypeFormatAndUserAndReadsPage()
	{
		using var harness = new Harness("""
			{"data":{"Page":{"values":[{"id":21,"title":{"romaji":"One Piece"},"siteUrl":"https://anilist.co/anime/21","type":"ANIME","format":"TV"}]},
			"User":{"id":42,"siteUrl":"https://anilist.co/user/42"}}}
			""");

		var response = await harness.Client.SearchMediaAsync("one piece", ListType.Anime, RequestOptions.AnimeList, MediaFormat.TV, UserId,
			CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("query").GetString()).IsEqualTo("one piece");
		await Assert.That(harness.Variables.GetProperty("type").GetString()).IsEqualTo("ANIME");
		await Assert.That(harness.Variables.GetProperty("formatIn").EnumerateArray().Single().GetString()).IsEqualTo("TV");
		await Assert.That(harness.Variables.GetProperty("userId").GetUInt32()).IsEqualTo(UserId);
		var media = response.Page.Values.Single();
		await Assert.That(media.Id).IsEqualTo(MediaId);
		await Assert.That(media.Title.Romaji).IsEqualTo("One Piece");
		await Assert.That(media.Format).IsEqualTo(MediaFormat.TV);
		await Assert.That(response.User!.Id).IsEqualTo(UserId);
	}

	[Test]
	public async Task GetMediaWithSeyuSendsIdAndTypeAndReadsMedia()
	{
		using var harness = new Harness("""
			{"data":{"Media":{"id":21,"title":{"english":"Monster"},"siteUrl":"https://anilist.co/manga/21","type":"MANGA","volumes":18}}}
			""");

		var media = await harness.Client.GetMediaWithSeyuAsync(MediaId, ListType.Manga, CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("id").GetUInt32()).IsEqualTo(MediaId);
		await Assert.That(harness.Variables.GetProperty("type").GetString()).IsEqualTo("MANGA");
		await Assert.That(media!.Title.English).IsEqualTo("Monster");
		await Assert.That(media.Type).IsEqualTo(ListType.Manga);
		await Assert.That(media.Volumes).IsEqualTo(Volumes);
	}

	private static string Ids(JsonElement variables, string name) =>
		string.Join(',', variables.GetProperty(name).EnumerateArray().Select(static e => e.GetUInt32()));

	private sealed class Harness : IDisposable
	{
		private readonly FakeHttpMessageHandler _handler;
		private readonly HttpClient _httpClient;
		private readonly GraphQLHttpClient _graphQLClient;
		private JsonDocument? _requestBody;

		public Harness(string responseJson)
		{
			this._handler = new FakeHttpMessageHandler(async (request, cancellationToken) =>
			{
				this._requestBody = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
				return new HttpResponseMessage(HttpStatusCode.OK)
				{
					Content = new StringContent(responseJson, Encoding.UTF8, "application/json"),
				};
			});
			this._httpClient = new HttpClient(this._handler, disposeHandler: false);
			var options = new GraphQLHttpClientOptions
			{
				EndPoint = new("https://graphql.anilist.co"),
			};
			this._graphQLClient = new GraphQLHttpClient(options, AniListGraphQLSerializer.Create(), this._httpClient);
			this.Client = new AniListClient(this._graphQLClient, NullLogger<AniListClient>.Instance);
		}

		public AniListClient Client { get; }

		public JsonElement Variables => this._requestBody!.RootElement.GetProperty("variables");

		public void Dispose()
		{
			this._requestBody?.Dispose();
			this._graphQLClient.Dispose();
			this._httpClient.Dispose();
			this._handler.Dispose();
		}
	}
}
