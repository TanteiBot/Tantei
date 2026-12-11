// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.Database.Models.Shikimori;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models;

namespace PaperMalKing.Shikimori.UpdateProvider.Tests;

public sealed class ShikiHistoryPagingTests
{
	private const uint NewestEntryId = 500;

	[Test]
	[Arguments(498u)]
	[Arguments(495u)]
	[Arguments(450u)]
	[Arguments(400u)]
	[Arguments(250u)]
	[Arguments(0u)]
	public async Task EveryEntryNewerThanTheLastOneIsReturnedOnce(uint lastEntryId)
	{
		var client = new FakeShikiClient
		{
			History = [.. Enumerable.Range(0, (int)NewestEntryId).Select(static i => new History { Id = NewestEntryId - (uint)i, Description = "", })],
		};

		var entries = await client.GetAllUserHistoryAfterEntryAsync(1, lastEntryId, ShikiUserFeatures.Default, TestContext.Current!.Execution.CancellationToken);

		await Assert.That(entries.Select(static e => e.Id).SequenceEqual(client.History.Select(static e => e.Id).Where(id => id > lastEntryId))).IsTrue();
	}
}
