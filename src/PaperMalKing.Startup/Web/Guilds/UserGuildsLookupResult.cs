// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.Startup.Web.Guilds;

public sealed class UserGuildsLookupResult
{
	private UserGuildsLookupResult(UserGuildsLookupStatus status, IReadOnlyList<DiscordPartialGuild> guilds)
	{
		this.Status = status;
		this.Guilds = guilds;
	}

	public static UserGuildsLookupResult ReauthRequired { get; } = new(UserGuildsLookupStatus.ReauthRequired, []);

	public static UserGuildsLookupResult DiscordUnavailable { get; } = new(UserGuildsLookupStatus.DiscordUnavailable, []);

	public UserGuildsLookupStatus Status { get; }

	public IReadOnlyList<DiscordPartialGuild> Guilds { get; }

	public static UserGuildsLookupResult Found(IReadOnlyList<DiscordPartialGuild> guilds) => new(UserGuildsLookupStatus.Found, guilds);
}