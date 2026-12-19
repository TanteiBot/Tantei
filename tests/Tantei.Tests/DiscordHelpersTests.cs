// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.Common;

namespace Tantei.Tests;

public sealed class DiscordHelpersTests
{
	[Test]
	public async Task MaskedUrlFormatsStringAndUriOverloads()
	{
		var fromString = DiscordHelpers.MaskedUrl("Example", "https://example.com/a");
		var fromUri = DiscordHelpers.MaskedUrl("Example", new Uri("https://example.com/b"));

		await Assert.That(fromString).IsEqualTo("[Example](https://example.com/a)");
		await Assert.That(fromUri).IsEqualTo("[Example](https://example.com/b)");
	}

	[Test]
	public async Task SpoilerWrapsTextInDoublePipes()
	{
		await Assert.That(DiscordHelpers.Spoiler("secret")).IsEqualTo("||secret||");
	}

	[Test]
	public async Task AttachedImageUrlPrefixesAttachmentScheme()
	{
		await Assert.That(DiscordHelpers.AttachedImageUrl("badge.png")).IsEqualTo("attachment://badge.png");
	}

	[Test]
	[Arguments("**bold**", "bold")]
	[Arguments("_italic_", "italic")]
	[Arguments("~~strike~~", "strike")]
	[Arguments("`code`", "code")]
	[Arguments("||spoiler||", "spoiler")]
	[Arguments("[link](https://example.com)", "linkhttps://example.com")]
	[Arguments("<@123>", "")]
	[Arguments("<@!123>", "")]
	[Arguments("<@&456>", "")]
	[Arguments("<#789>", "")]
	[Arguments(@"\escaped", @"\escaped")]
	[Arguments("> quote", "> quote")]
	[Arguments("# heading", "# heading")]
	[Arguments("@everyone", "@everyone")]
	public async Task StripRemovesMarkdownFormattingAndMentions(string input, string expected)
	{
		await Assert.That(DiscordHelpers.Strip(input)).IsEqualTo(expected);
	}
}
