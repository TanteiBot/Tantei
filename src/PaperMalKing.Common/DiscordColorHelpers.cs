// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using NetCord;

namespace PaperMalKing.Common;

public static class DiscordColorHelpers
{
	public static bool TryParseHex(string? value, out Color color)
	{
		color = default;

		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}

		var span = value.AsSpan().Trim();
		if (span.StartsWith('#'))
		{
			span = span[1..];
		}

		if (span.Length != 6)
		{
			return false;
		}

		foreach (var ch in span)
		{
			if (!char.IsAsciiHexDigit(ch))
			{
				return false;
			}
		}

		if (!int.TryParse(span, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
		{
			return false;
		}

		color = new Color(rgb);
		return true;
	}

	public static Color ParseHex(string value)
	{
		return TryParseHex(value, out var color)
			? color
			: throw new FormatException($"Color value '{value}' is not a valid [#]RRGGBB hex color.");
	}
}
