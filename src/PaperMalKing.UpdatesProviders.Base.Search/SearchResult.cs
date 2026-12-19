// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal sealed class SearchResult(
	uint id,
	string primaryTitle,
	MatchRank rank,
	string optionDescription,
	Func<PickerSearchContext, CancellationToken, Task<EmbedProperties>> buildEmbed)
{
	private readonly Func<PickerSearchContext, CancellationToken, Task<EmbedProperties>> _buildEmbed = buildEmbed;

	public MatchRank Rank { get; } = rank;

	public uint Id { get; } = id;

	public string PrimaryTitle { get; } = primaryTitle;

	public string OptionDescription { get; } = optionDescription;

	public Task<EmbedProperties> BuildEmbedAsync(PickerSearchContext context, CancellationToken ct) => this._buildEmbed(context, ct);
}
