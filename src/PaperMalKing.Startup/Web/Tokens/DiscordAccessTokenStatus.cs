// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.Startup.Web.Tokens;

public enum DiscordAccessTokenStatus
{
	Valid = 0,

	ReauthRequired = 1,

	DiscordUnavailable = 2,
}
