// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;

namespace PaperMalKing.AniList.UpdateProvider;

internal static class ProviderConstants
{
	public const string Name = "AniList";

	public const string Url = "https://anilist.co";

	public const string IconUrl = "https://anilist.co/img/icons/android-chrome-512x512.png";

	/// <summary>
	/// Completed.
	/// </summary>
	public static readonly Color AniListGreen = new(0x7BD555);

	/// <summary>
	/// Planned.
	/// </summary>
	public static readonly Color AniListOrange = new(0xF79A63);

	/// <summary>
	/// Dropped.
	/// </summary>
	public static readonly Color AniListRed = new(0xE85D75);

	/// <summary>
	/// Paused.
	/// </summary>
	public static readonly Color AniListPeach = new(0xFA7A7A);

	/// <summary>
	/// Current.
	/// </summary>
	public static readonly Color AniListBlue = new(0x3DB4F2);
}
