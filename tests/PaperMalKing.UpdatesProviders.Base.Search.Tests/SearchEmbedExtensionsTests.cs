// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search.Tests;

public sealed class SearchEmbedExtensionsTests
{
	private const int AuthorNameLimit = 256;
	private const int UrlLimit = 2048;
	private const string AvatarUrl = "https://cdn.discordapp.com/avatars/1/avatar.png";

	[Test]
	public async Task WithRequestedByAuthorSetsTheNameAndAvatar()
	{
		var builder = new EmbedProperties().WithRequestedByAuthor("nodan", AvatarUrl);

		await Assert.That(builder.Author!.Name).IsEqualTo("Requested by nodan");
		await Assert.That(builder.Author.IconUrl).IsEqualTo(AvatarUrl);
	}

	[Test]
	public async Task WithRequestedByAuthorTruncatesAnOverlongName()
	{
		var builder = new EmbedProperties().WithRequestedByAuthor(new string('n', 300), AvatarUrl);

		await Assert.That(builder.Author!.Name!.Length).IsLessThanOrEqualTo(AuthorNameLimit);
		await Assert.That(builder.Author.Name.EndsWith('…', StringComparison.Ordinal)).IsTrue();
	}

	[Test]
	public async Task WithRequestedByAuthorDropsAWhitespaceAvatar()
	{
		var builder = new EmbedProperties().WithRequestedByAuthor("nodan", "   ");

		await Assert.That(builder.Author!.IconUrl).IsNull();
	}

	[Test]
	public async Task WithRequestedByAuthorDropsAnOverlongAvatarUrl()
	{
		var builder = new EmbedProperties().WithRequestedByAuthor("nodan", new string('a', UrlLimit + 1));

		await Assert.That(builder.Author!.IconUrl).IsNull();
	}

	[Test]
	public async Task WithRequestedByAuthorRejectsAWhitespaceRequesterName()
	{
		await Assert.That(static () => new EmbedProperties().WithRequestedByAuthor(" ", AvatarUrl)).Throws<ArgumentException>();
	}
}
