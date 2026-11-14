// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using PaperMalKing.MyAnimeList.Wrapper.Abstractions.Converters;

namespace PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.Base;

[SuppressMessage("StyleCop.CSharp.OrderingRules", "SA1206:Declaration keywords should follow order", Justification = "Visibility comes first")]
public closed class BaseListEntryStatus<TListStatus>
	where TListStatus : unmanaged, Enum
{
	public byte GetStatusAsUnderlyingType()
	{
		Debug.Assert(Enum.GetUnderlyingType(typeof(TListStatus)) == typeof(byte), $"{nameof(TListStatus)} must be a {nameof(Byte)}");
		var status = this.Status;
		return Unsafe.BitCast<TListStatus, byte>(status);
	}

	[JsonPropertyName("status")]
	public required TListStatus Status { get; init; }

	[JsonPropertyName("score")]
	public required byte Score { get; init; }

	public abstract ulong ProgressedSubEntries { get; }

	public abstract bool IsReprogressing { get; }

	public abstract ulong ReprogressTimes { get; }

	[JsonPropertyName("tags")]
	public IReadOnlyList<string>? Tags { get; init; }

	[JsonPropertyName("comments")]
	public string? Comments { get; init; }

	[JsonPropertyName("updated_at")]
	public required DateTimeOffset UpdatedAt { get; init; }

	[JsonPropertyName("start_date")]
	[JsonConverter(typeof(DateOnlyFromMalConverter))]
	public DateOnly? StartDate { get; init; }

	[JsonPropertyName("finish_date")]
	[JsonConverter(typeof(DateOnlyFromMalConverter))]
	public DateOnly? FinishDate { get; init; }
}