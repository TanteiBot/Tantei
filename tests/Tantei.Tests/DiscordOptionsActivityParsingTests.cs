// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using PaperMalKing.Startup.Options;

namespace Tantei.Tests;

public sealed class DiscordOptionsActivityParsingTests
{
	[Test]
	[Arguments("ListeningTo", UserActivityType.Listening)]
	[Arguments("listeningto", UserActivityType.Listening)]
	[Arguments("LISTENINGTO", UserActivityType.Listening)]
	[Arguments("Listening", UserActivityType.Listening)]
	[Arguments("Playing", UserActivityType.Playing)]
	[Arguments("Watching", UserActivityType.Watching)]
	[Arguments("Streaming", UserActivityType.Streaming)]
	[Arguments("Competing", UserActivityType.Competing)]
	[Arguments("Custom", UserActivityType.Custom)]
	public async Task ParseActivityTypeHandlesAliasesAndStandardValues(string input, UserActivityType expected)
	{
		var logger = new RecordingLogger<DiscordOptions>();

		var actual = DiscordOptions.DiscordActivityOptions.ParseActivityType(input, logger);

		await Assert.That(actual).IsEqualTo(expected);
		await Assert.That(logger.Entries).IsEmpty();
	}

	[Test]
	[Arguments("Online", UserStatusType.Online)]
	[Arguments("idle", UserStatusType.Idle)]
	[Arguments("DoNotDisturb", UserStatusType.DoNotDisturb)]
	[Arguments("Invisible", UserStatusType.Invisible)]
	[Arguments("Offline", UserStatusType.Offline)]
	public async Task ParseStatusTypeHandlesStandardValues(string input, UserStatusType expected)
	{
		var logger = new RecordingLogger<DiscordOptions>();

		var actual = DiscordOptions.DiscordActivityOptions.ParseStatusType(input, logger);

		await Assert.That(actual).IsEqualTo(expected);
		await Assert.That(logger.Entries).IsEmpty();
	}

	[Test]
	public async Task UnknownActivityAndStatusWarnAndFallBackToPlayingAndOnline()
	{
		var logger = new RecordingLogger<DiscordOptions>();
		var options = new DiscordOptions.DiscordActivityOptions
		{
			ActivityType = "UnknownActivity",
			PresenceText = "tracking anime",
			TimeToBeDisplayedInMilliseconds = 1000,
			Status = "UnknownStatus",
		};

		var (activityType, status) = options.ParsePresence(logger);

		const int expectedWarningCount = 2;
		await Assert.That(activityType).IsEqualTo(UserActivityType.Playing);
		await Assert.That(status).IsEqualTo(UserStatusType.Online);
		await Assert.That(logger.Entries).Count().IsEqualTo(expectedWarningCount);
		await Assert.That(logger.Entries.TrueForAll(static entry => entry.Level == LogLevel.Warning)).IsTrue();
	}
}
