// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;

namespace PaperMalKing.MyAnimeList.UpdateProvider;

internal static class Constants
{
	public const string Name = "MyAnimeList";

	public const string OfficialApiHttpClientName = "OfficialApiMyAnimeList";

	public const string UnOfficialApiHttpClientName = $"Un{OfficialApiHttpClientName}";

	public const string OfficialApiHeaderName = "X-MAL-CLIENT-ID";

	public const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/129.0.0.0 Safari/537.36";

	/// <summary>
	/// Discord doesn't support .ico formats in footer icons.
	/// </summary>
	public const string FavIcon = "https://cdn.myanimelist.net/images/MalAppIcon_180px.png";

	public static readonly Color MalGreen = new(0x2DB039);

	public static readonly Color MalBlue = new(0x26448F);

	public static readonly Color MalYellow = new(0xF9D457);

	public static readonly Color MalRed = new(0xA12F31);

	public static readonly Color MalGrey = new(0xC3C3C3);
}
