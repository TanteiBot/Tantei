// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;

namespace PaperMalKing.Shikimori.UpdateProvider.Achievements;

public sealed record ShikiAchievement(string Id, byte Level, string Image, Color? BorderColor, string TitleRussian, string? TextRussian, string TitleEnglish,
									  string? TextEnglish, string? HumanName);
