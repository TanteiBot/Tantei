// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using GraphQL.Client.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models;
using PaperMalKing.Shikimori.Wrapper.GraphQL;

namespace PaperMalKing.Shikimori.Wrapper.Tests;

public sealed class ShikiClientRestTests
{
	private const uint Page = 2;

	private const byte Limit = 10;

	[Test]
	public async Task AchievementsAreRequestedThroughTheQueryString()
	{
		HttpRequestMessage? sent = null;
		const string payload = """[{"neko_id":"romance","level":1},{"neko_id":"romance","level":2},{"neko_id":"durarara","level":0}]""";
		using var handler = new FakeHttpMessageHandler(request =>
		{
			sent = request;
			return JsonResponse(HttpStatusCode.OK, payload);
		});

		var achievements = await RunAsync(handler, static client => client.GetUserAchievementsAsync(302989, CancellationToken.None));

		await Assert.That(sent!.RequestUri!.PathAndQuery).IsEqualTo("/api/achievements?user_id=302989");
		await Assert.That(sent.Content).IsNull();
		await Assert.That(achievements.Single()).IsEqualTo(new UserAchievement("romance", 2));
	}

	[Test]
	public async Task RejectedAchievementsRequestReturnsNothing()
	{
		using var handler = new FakeHttpMessageHandler(static _ => JsonResponse(HttpStatusCode.UnprocessableEntity, """{"errors":["Invalid user_id"]}"""));

		var achievements = await RunAsync(handler, static client => client.GetUserAchievementsAsync(1, CancellationToken.None));

		await Assert.That(achievements).IsEmpty();
	}

	[Test]
	[Arguments(HistoryRequestOptions.Any, "/api/users/1/history?page=2&limit=10")]
	[Arguments(HistoryRequestOptions.Anime, "/api/users/1/history?page=2&limit=10&target_type=Anime")]
	[Arguments(HistoryRequestOptions.Manga, "/api/users/1/history?page=2&limit=10&target_type=Manga")]
	public async Task HistoryIsRequestedThroughTheQueryString(HistoryRequestOptions options, string expected)
	{
		HttpRequestMessage? sent = null;
		using var handler = new FakeHttpMessageHandler(request =>
		{
			sent = request;
			return JsonResponse(HttpStatusCode.OK, "[]");
		});

		await RunAsync(handler, client => client.GetUserHistoryAsync(1, Page, Limit, options, CancellationToken.None));

		await Assert.That(sent!.RequestUri!.PathAndQuery).IsEqualTo(expected);
		await Assert.That(sent.Content).IsNull();
	}

	private static async Task<T> RunAsync<T>(FakeHttpMessageHandler handler, Func<ShikiClient, Task<T>> action)
	{
		using var httpClient = new HttpClient(handler, disposeHandler: false) { BaseAddress = new(Abstractions.Constants.BaseUrl), };
		using var graphQlClient = new GraphQLHttpClient(Abstractions.Constants.GraphQlBaseUrl, ShikiGraphQLSerializer.Create());

		return await action(new(httpClient, NullLogger<ShikiClient>.Instance, graphQlClient));
	}

	private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) => new(statusCode)
	{
		Content = new StringContent(json, Encoding.UTF8, "application/json"),
	};
}
