// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Humanizer;
using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal static class SearchEmbedExtensions
{
	private const int AuthorNameLimit = 256;
	private const int UrlLimit = 2048;

	public static EmbedProperties WithRequestedByAuthor(this EmbedProperties embed, string requesterDisplayName, string? avatarUrl)
	{
		ArgumentNullException.ThrowIfNull(embed);
		ArgumentException.ThrowIfNullOrWhiteSpace(requesterDisplayName);
		embed.Author = new()
		{
			Name = $"Requested by {requesterDisplayName}".Truncate(AuthorNameLimit),
			IconUrl = IsValidAvatarUrl(avatarUrl) ? avatarUrl : null,
		};
		return embed;
	}

	private static bool IsValidAvatarUrl([NotNullWhen(true)] string? url) => !string.IsNullOrWhiteSpace(url) && url.Length <= UrlLimit;
}
