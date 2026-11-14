// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using PaperMalKing.Common.Json;

namespace PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.Base;

[SuppressMessage("StyleCop.CSharp.OrderingRules", "SA1206:Declaration keywords should follow order", Justification = "Visibility comes first")]
public closed class BaseListEntryNode<TMediaType, TStatus>
	where TMediaType : unmanaged, Enum
	where TStatus : unmanaged, Enum
{
	[JsonPropertyName("id")]
	public required uint Id { get; init; }

	[JsonPropertyName("title")]
	[JsonConverter(typeof(ClearableStringPoolingJsonConverter))]
	public required string Title { get; init; }

	[JsonPropertyName("main_picture")]
	public Picture? Picture { get; init; }

	[JsonPropertyName("synopsis")]
	public string? Synopsis { get; init; }

	[JsonPropertyName("genres")]
	public IReadOnlyList<Genre>? Genres { get; init; }

	[JsonPropertyName("media_type")]
	public required TMediaType MediaType { get; init; }

	[JsonPropertyName("status")]
	public required TStatus Status { get; init; }

	public abstract string Url { get; }

	public abstract uint TotalSubEntries { get; }
}