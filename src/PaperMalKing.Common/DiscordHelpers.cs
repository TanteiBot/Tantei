// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.RegularExpressions;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace PaperMalKing.Common;

public static partial class DiscordHelpers
{
	[GeneratedRegex(@"(?:<(?:\@!?|\@&|#)\d+>|[\*_~`|\[\]\(\)])", RegexOptions.Compiled | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
	private static partial Regex StripMarkdownRegex { get; }

	public static string ToDiscordMention(ulong id) => $"<@!{id}>";

	public static string MaskedUrl(string text, string url) => MaskedUrl(text, new Uri(url, UriKind.RelativeOrAbsolute));

	public static string MaskedUrl(string text, Uri url) => $"[{text}]({url})";

	public static string Spoiler(string text) => $"||{text}||";

	public static string AttachedImageUrl(string filename) => $"attachment://{filename}";

	public static string Strip(string text) => StripMarkdownRegex.Replace(text, string.Empty);

	public static Task<DiscordMessage> EditResponseAsync(this BaseContext context, DiscordEmbed embed)
	{
		return context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(embed));
	}
}
