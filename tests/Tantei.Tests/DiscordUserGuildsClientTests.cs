// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using DSharpPlus;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Guilds;

namespace Tantei.Tests;

public sealed class DiscordUserGuildsClientTests
{
	private const string GuildsPayload = """
		[
			{"id":"200","name":"With icon","icon":"a1b2c3","permissions":"32"},
			{"id":"18446744073709551615","name":"Without icon","icon":null,"permissions":"8"}
		]
		""";

	[Test]
	public async Task DeserializesAndMapsEveryGuildInTheList()
	{
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;
		using var handler = new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK) { Content = new StringContent(GuildsPayload), });
		using var httpClient = new HttpClient(handler) { BaseAddress = new(DiscordApiConstants.BaseUrl), };

		var guilds = await new DiscordUserGuildsClient(httpClient).GetGuildsAsync("access", cancellationToken);

		await Assert.That(guilds).IsEquivalentTo(
		[
			new DiscordPartialGuild(200UL, "With icon", "https://cdn.discordapp.com/icons/200/a1b2c3.png", Permissions.ManageGuild),
			new DiscordPartialGuild(ulong.MaxValue, "Without icon", IconUrl: null, Permissions.Administrator),
		]);
	}
}
