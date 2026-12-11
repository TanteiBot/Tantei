// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace PaperMalKing.Database.Models.MyAnimeList;

[SuppressMessage("StyleCop.CSharp.OrderingRules", "SA1206:Declaration keywords should follow order", Justification = "Visibility comes first")]
public closed class BaseMalListFavorite : BaseMalFavorite
{
	[DatabaseGenerated(DatabaseGeneratedOption.None)]
	[Required]
	public required string Type { get; init; }

	[DatabaseGenerated(DatabaseGeneratedOption.None)]
	public required ushort StartYear { get; init; }
}