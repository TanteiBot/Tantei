// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.AniList.Wrapper.Abstractions.Models;

namespace PaperMalKing.AniList.UpdateProvider;

internal readonly union ResolvedFavourite(Media, Character, Staff, Studio);
