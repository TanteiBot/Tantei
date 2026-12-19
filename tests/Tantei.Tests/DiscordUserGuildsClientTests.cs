// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using NetCord;
using NetCord.Rest;
using PaperMalKing.Startup.Web.Guilds;

namespace Tantei.Tests;

public sealed class DiscordUserGuildsClientTests
{
	private const string GuildsPayload = """
		[
			{"id":"200","name":"With icon","icon":"a1b2c3","permissions":"32"},
			{"id":"201","name":"With animated icon","icon":"a_b1c2d3","permissions":"32"},
			{"id":"18446744073709551615","name":"Without icon","icon":null,"permissions":"8"}
		]
		""";

	[Test]
	public async Task DeserializesAndMapsEveryGuildInTheListAndSendsBearerHeader()
	{
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;
		string? authorization = null;
		using var handler = new FakeHttpMessageHandler(request =>
		{
			authorization = request.Headers.Authorization?.ToString();
			return new(HttpStatusCode.OK)
			{
				Content = new StringContent(GuildsPayload, Encoding.UTF8, "application/json"),
			};
		});

		var guilds = await new DiscordUserGuildsClient(new FakeHttpMessageHandlerFactory(handler)).GetGuildsAsync("access", cancellationToken);

		await Assert.That(authorization).IsEqualTo("Bearer access");
		await Assert.That(guilds).IsEquivalentTo(
		[
			new DiscordPartialGuild(200UL, "With icon", "https://cdn.discordapp.com/icons/200/a1b2c3.png", Permissions.ManageGuild),
			new DiscordPartialGuild(201UL, "With animated icon", "https://cdn.discordapp.com/icons/201/a_b1c2d3.gif", Permissions.ManageGuild),
			new DiscordPartialGuild(ulong.MaxValue, "Without icon", IconUrl: null, Permissions.Administrator),
		]);
	}

	[Test]
	[Arguments(HttpStatusCode.Unauthorized)]
	[Arguments(HttpStatusCode.InternalServerError)]
	public async Task ThrowsRestExceptionForNonSuccessStatusCodes(HttpStatusCode statusCode)
	{
		var cancellationToken = TestContext.Current!.Execution.CancellationToken;
		using var handler = new FakeHttpMessageHandler(_ => new(statusCode));

		var exception = await Assert.ThrowsAsync<RestException>(
			() => new DiscordUserGuildsClient(new FakeHttpMessageHandlerFactory(handler)).GetGuildsAsync("access", cancellationToken));

		await Assert.That(exception!.StatusCode).IsEqualTo(statusCode);
	}
}
