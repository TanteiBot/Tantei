// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal sealed record PickerView(string Content, IReadOnlyList<IMessageComponentProperties> Components)
{
	public static PickerView Terminal(string content) => new(content, []);
}
