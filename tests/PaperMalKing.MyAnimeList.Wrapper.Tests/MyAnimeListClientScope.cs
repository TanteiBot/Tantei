// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models;

namespace PaperMalKing.MyAnimeList.Wrapper.Tests;

internal sealed class MyAnimeListClientScope : IDisposable
{
	private readonly FakeHttpMessageHandler _unofficialHandler;
	private readonly HttpClient _unofficialClient;
	private readonly HttpClient _officialClient;

	public MyAnimeListClientScope(HttpMessageHandler officialHandler)
	{
		this._unofficialHandler = new(_ => throw new InvalidOperationException("The unofficial client should not be used"));
		this._unofficialClient = new(this._unofficialHandler, disposeHandler: false);
		this._officialClient = new(officialHandler, disposeHandler: false);
		this.Client = new(NullLogger<MyAnimeListClient>.Instance, this._unofficialClient, this._officialClient, new UnusedEnrichment());
	}

	public MyAnimeListClient Client { get; }

	public static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
	{
		Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
	};

	public static string[] GetFields(Uri uri)
	{
		var fieldsPart = uri.Query[1..].Split('&', StringSplitOptions.RemoveEmptyEntries)
			.Single(static part => part.StartsWith("fields=", StringComparison.Ordinal));
		return Uri.UnescapeDataString(fieldsPart["fields=".Length..]).Split(',');
	}

	public void Dispose()
	{
		this._unofficialClient.Dispose();
		this._officialClient.Dispose();
		this._unofficialHandler.Dispose();
	}

	private sealed class UnusedEnrichment : IMyAnimeListEnrichment
	{
		public Task<MediaInfo> GetAnimeDetailsAsync(long id, CancellationToken cancellationToken) => throw new InvalidOperationException();

		public Task<MediaInfo> GetMangaDetailsAsync(long id, CancellationToken cancellationToken) => throw new InvalidOperationException();

		public Task<IReadOnlyList<SeyuInfo>> GetAnimeSeiyuAsync(long id, CancellationToken cancellationToken) =>
			throw new InvalidOperationException();

		public Task<EntityInfo> GetCharacterInfoAsync(long id, bool withDescription, CancellationToken cancellationToken) =>
			throw new InvalidOperationException();

		public Task<EntityInfo> GetPersonInfoAsync(long id, bool withDescription, CancellationToken cancellationToken) =>
			throw new InvalidOperationException();

		public Task<EntityInfo> GetStudioInfoAsync(long id, CancellationToken cancellationToken) => throw new InvalidOperationException();
	}
}
