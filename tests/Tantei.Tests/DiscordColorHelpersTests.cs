// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.Common;

namespace Tantei.Tests;

public sealed class DiscordColorHelpersTests
{
	private const int GreenHex = 0x10C710;
	private const int PureGreenHex = 0x00FF00;
	private const int BlackHex = 0x000000;
	private const int WhiteHex = 0xFFFFFF;

	[Test]
	[Arguments("#10c710", GreenHex)]
	[Arguments("#10C710", GreenHex)]
	[Arguments("10c710", GreenHex)]
	[Arguments("  #00ff00  ", PureGreenHex)]
	[Arguments("000000", BlackHex)]
	[Arguments("#FFFFFF", WhiteHex)]
	public async Task TryParseHexAcceptsValidSixDigitHex(string input, int expectedRawValue)
	{
		var parsed = DiscordColorHelpers.TryParseHex(input, out var color);

		await Assert.That(parsed).IsTrue();
		await Assert.That(color.RawValue).IsEqualTo(expectedRawValue);
		await Assert.That(DiscordColorHelpers.ParseHex(input).RawValue).IsEqualTo(expectedRawValue);
	}

	[Test]
	[Arguments(null)]
	[Arguments("")]
	[Arguments("   ")]
	[Arguments("#fff")]
	[Arguments("fff")]
	[Arguments("#12345678")]
	[Arguments("12345678")]
	[Arguments("0x10c710")]
	[Arguments("##10c710")]
	[Arguments("#10c71g")]
	[Arguments("not-a-color")]
	[Arguments("+12345")]
	public async Task TryParseHexRejectsInvalidFormats(string? input)
	{
		var parsed = DiscordColorHelpers.TryParseHex(input, out var color);

		await Assert.That(parsed).IsFalse();
		await Assert.That(color.RawValue).IsEqualTo(BlackHex);
	}

	[Test]
	public async Task ParseHexThrowsFormatExceptionForInvalidInput()
	{
		await Assert.That(() => DiscordColorHelpers.ParseHex("#fff")).Throws<FormatException>();
	}
}
