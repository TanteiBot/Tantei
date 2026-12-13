// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace PaperMalKing.MyAnimeList.Wrapper.Abstractions.Models.List.Official.Base;

[SuppressMessage("StyleCop.CSharp.OrderingRules", "SA1206:Declaration keywords should follow order", Justification = "Visibility comes first")]
public closed class BaseListEntry<TNode, TStatus, TMediaType, TNodeStatus, TListStatus>
	where TNode : BaseListEntryNode<TMediaType, TNodeStatus>
	where TStatus : BaseListEntryStatus<TListStatus>
	where TMediaType : unmanaged, Enum
	where TNodeStatus : unmanaged, Enum
	where TListStatus : unmanaged, Enum
{
	[JsonPropertyName("node")]
	public required TNode Node { get; init; }

	[JsonPropertyName("list_status")]
	public required TStatus Status { get; init; }
}
