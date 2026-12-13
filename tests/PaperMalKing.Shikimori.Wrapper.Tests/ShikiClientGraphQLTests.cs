// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PaperMalKing.Common.Enums;
using PaperMalKing.Shikimori.Wrapper.Abstractions;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models.Media;
using PaperMalKing.Shikimori.Wrapper.GraphQL;

namespace PaperMalKing.Shikimori.Wrapper.Tests;

public sealed class ShikiClientGraphQLTests
{
	private const uint UserId = 42;
	private const string Nickname = "N0D4N";
	private const ulong AnimeId = 5114;
	private const ulong MangaId = 2;
	private const uint Episodes = 64;
	private const uint Volumes = 41;

	[Test]
	public async Task GetUserByNicknameSendsNicknameAndReadsUser()
	{
		using var harness = new Harness("""{"data":{"users":[{"id":42,"nickname":"N0D4N","avatarUrl":"https://shikimori.io/avatar.png"}]}}""");

		var user = await harness.Client.GetUserByNicknameAsync(Nickname, CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("nickname").GetString()).IsEqualTo(Nickname);
		await Assert.That(user.Id).IsEqualTo(UserId);
		await Assert.That(user.Nickname).IsEqualTo(Nickname);
		await Assert.That(user.ImageUrl).IsEqualTo("https://shikimori.io/avatar.png");
	}

	[Test]
	public async Task GetUserByIdSendsIdInQueryAndReadsUser()
	{
		using var harness = new Harness("""{"data":{"users":[{"id":42,"nickname":"N0D4N"}]}}""");

		var user = await harness.Client.GetUserByIdAsync(UserId, CancellationToken.None);

		await Assert.That(harness.Query).Contains("ids: [42]");
		await Assert.That(user.Id).IsEqualTo(UserId);
		await Assert.That(user.Nickname).IsEqualTo(Nickname);
	}

	[Test]
	public async Task GetAnimeMediaSendsIdsAndReadsAnime()
	{
		using var harness = new Harness("""
			{"data":{"media":[{"id":5114,"name":"Fullmetal Alchemist: Brotherhood","kind":"tv","episodes":64,
			"studios":[{"id":4,"name":"Bones"}],"url":"/animes/5114"}]}}
			""");

		var media = await harness.Client.GetMediaAsync<AnimeMedia>(AnimeId, ListEntryType.Anime, RequestOptions.None, CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("ids").GetString()).IsEqualTo("5114");
		await Assert.That(media!.Id).IsEqualTo(AnimeId);
		await Assert.That(media.Name).IsEqualTo("Fullmetal Alchemist: Brotherhood");
		await Assert.That(media.Episodes).IsEqualTo(Episodes);
		await Assert.That(media.Studios.Single().Name).IsEqualTo("Bones");
		await Assert.That(media.Url).IsEqualTo("https://shikimori.io/animes/5114");
	}

	[Test]
	public async Task GetMangaMediaSendsIdsAndReadsManga()
	{
		using var harness = new Harness("""
			{"data":{"media":[{"id":2,"name":"Berserk","kind":"manga","volumes":41,"url":"/mangas/2"}]}}
			""");

		var media = await harness.Client.GetMediaAsync<MangaMedia>(MangaId, ListEntryType.Manga, RequestOptions.None, CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("ids").GetString()).IsEqualTo("2");
		await Assert.That(media!.Id).IsEqualTo(MangaId);
		await Assert.That(media.Name).IsEqualTo("Berserk");
		await Assert.That(media.Volumes).IsEqualTo(Volumes);
		await Assert.That(media.Url).IsEqualTo("https://shikimori.io/mangas/2");
	}

	[Test]
	public async Task SearchAnimeSendsSearchVariable()
	{
		using var harness = new Harness("""{"data":{"media":[]}}""");

		await harness.Client.SearchAnimeAsync("Fullmetal", kind: null, includeNsfw: false, CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("search").GetString()).IsEqualTo("Fullmetal");
	}

	[Test]
	public async Task SearchMangaSendsSearchVariable()
	{
		using var harness = new Harness("""{"data":{"media":[]}}""");

		await harness.Client.SearchMangaAsync("Berserk", kind: null, includeNsfw: false, CancellationToken.None);

		await Assert.That(harness.Variables.GetProperty("search").GetString()).IsEqualTo("Berserk");
	}

	private sealed class Harness : IDisposable
	{
		private readonly GraphQlStubEndpoint _endpoint;
		private readonly FakeHttpMessageHandler _restHandler;
		private readonly HttpClient _restClient;

		public Harness(string responseJson)
		{
			this._endpoint = new GraphQlStubEndpoint(responseJson, new(Abstractions.Constants.GraphQlBaseUrl), ShikiGraphQLSerializer.Create());
			this._restHandler = new(_ => throw new InvalidOperationException("The REST client should not be used"));
			this._restClient = new HttpClient(this._restHandler, disposeHandler: false);
			this.Client = new ShikiClient(this._restClient, NullLogger<ShikiClient>.Instance, this._endpoint.Client);
		}

		public ShikiClient Client { get; }

		public JsonElement Variables => this._endpoint.Variables;

		public string Query => this._endpoint.Query;

		public void Dispose()
		{
			this._endpoint.Dispose();
			this._restClient.Dispose();
			this._restHandler.Dispose();
		}
	}
}
