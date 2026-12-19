// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal static class SearchChannelGate
{
	public static bool CanPostEmbed(Permissions permissions, bool isThread) =>
		permissions.HasFlag(Permissions.Administrator) ||
		(permissions.HasFlag(Permissions.EmbedLinks) &&
		 permissions.HasFlag(isThread ? Permissions.SendMessagesInThreads : Permissions.SendMessages));
}
