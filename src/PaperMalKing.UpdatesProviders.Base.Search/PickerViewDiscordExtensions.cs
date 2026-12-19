// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal static class PickerViewDiscordExtensions
{
	public static void ApplyTo(this PickerView view, MessageOptions options)
	{
		options.Content = view.Content;
		options.Components = view.Components;
	}
}
