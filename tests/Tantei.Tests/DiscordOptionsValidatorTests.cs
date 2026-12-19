// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Options;
using PaperMalKing.Startup.Options;

namespace Tantei.Tests;

public sealed class DiscordOptionsValidatorTests
{
	[Test]
	public async Task SingleValidActivityPasses()
	{
		var result = Validate(Activity());

		await Assert.That(result.Succeeded).IsTrue();
	}

	[Test]
	public async Task SingleActivityWithEmptyPresenceTextFails()
	{
		var result = Validate(Activity(presenceText: ""));

		await Assert.That(result.Failed).IsTrue();
		await Assert.That(result.Failures).Contains(static failure => failure.Contains(nameof(DiscordOptions.DiscordActivityOptions.PresenceText), StringComparison.Ordinal));
	}

	[Test]
	public async Task SingleActivityWithZeroDisplayTimeFails()
	{
		var result = Validate(Activity(timeToBeDisplayedInMilliseconds: 0));

		await Assert.That(result.Failed).IsTrue();
		await Assert.That(result.Failures).Contains(static failure => failure.Contains(nameof(DiscordOptions.DiscordActivityOptions.TimeToBeDisplayedInMilliseconds), StringComparison.Ordinal));
	}

	[Test]
	public async Task OneInvalidActivityAmongSeveralFails()
	{
		var result = Validate(Activity(), Activity(status: ""));

		await Assert.That(result.Failed).IsTrue();
		await Assert.That(result.Failures).Contains(static failure => failure.Contains(nameof(DiscordOptions.DiscordActivityOptions.Status), StringComparison.Ordinal));
	}

	[Test]
	public async Task NoActivitiesFails()
	{
		var result = Validate();

		await Assert.That(result.Failed).IsTrue();
		await Assert.That(result.Failures).Contains(static failure => failure.Contains(nameof(DiscordOptions.Activities), StringComparison.Ordinal));
	}

	[Test]
	public async Task EmptyTokenFails()
	{
		var options = new DiscordOptions
		{
			Token = "",
			ClientId = "client-id",
			ClientSecret = "client-secret",
			Activities = [Activity()],
		};

		var result = new DiscordOptionsValidator().Validate(name: null, options);

		await Assert.That(result.Failed).IsTrue();
		await Assert.That(result.Failures).Contains(static failure => failure.Contains(nameof(DiscordOptions.Token), StringComparison.Ordinal));
	}

	private static ValidateOptionsResult Validate(params DiscordOptions.DiscordActivityOptions[] activities)
	{
		var options = new DiscordOptions
		{
			Token = "token",
			ClientId = "client-id",
			ClientSecret = "client-secret",
			Activities = activities,
		};

		return new DiscordOptionsValidator().Validate(name: null, options);
	}

	private static DiscordOptions.DiscordActivityOptions Activity(
		string activityType = "Playing",
		string presenceText = "with lists",
		int timeToBeDisplayedInMilliseconds = 1000,
		string status = "Online") =>
		new()
		{
			ActivityType = activityType,
			PresenceText = presenceText,
			TimeToBeDisplayedInMilliseconds = timeToBeDisplayedInMilliseconds,
			Status = status,
		};
}
