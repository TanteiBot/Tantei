// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.Startup.Web;

public static class InviteRedirects
{
	public const string Forbidden = "/me?inviteError=forbidden";

	public const string NotInvitable = "/me?inviteError=not-invitable";

	public const string ReauthRequired = "/me?inviteError=reauth-required";

	public const string DiscordUnavailable = "/me?inviteError=discord-unavailable";

	private const string InvitePage = "/me";

	public static readonly string SignedOut = $"/?error=signed-out&returnUrl={Uri.EscapeDataString(SignInRedirects.SanitizeReturnUrl(InvitePage))}";
}
