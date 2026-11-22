// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.AniList.Wrapper.GraphQL;

internal sealed record CheckForUpdatesVariables(uint UserId, byte Page, long ActivitiesFilterTimeStamp, ushort PerChunk, ushort Chunk);