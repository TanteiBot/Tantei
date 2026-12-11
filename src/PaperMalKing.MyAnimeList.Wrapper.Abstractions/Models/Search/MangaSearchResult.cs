// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json.Serialization;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.MangaList;

namespace PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.Search;

public sealed class MangaSearchResult : BaseSearchResult
{
	[JsonPropertyName("media_type")]
	public required MangaMediaType MediaType { get; init; }

	[JsonPropertyName("status")]
	public required MangaPublishingStatus Status { get; init; }

	[JsonPropertyName("num_chapters")]
	public required uint Chapters { get; init; }

	[JsonPropertyName("num_volumes")]
	public required uint Volumes { get; init; }

	[JsonPropertyName("authors")]
	public IReadOnlyList<Author>? Authors { get; init; }
}
