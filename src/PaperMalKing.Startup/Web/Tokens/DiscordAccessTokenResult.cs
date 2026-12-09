// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;

namespace PaperMalKing.Startup.Web.Tokens;

public sealed class DiscordAccessTokenResult
{
	private DiscordAccessTokenResult(DiscordAccessTokenStatus status, string? accessToken)
	{
		this.Status = status;
		this.AccessToken = accessToken;
	}

	public static DiscordAccessTokenResult ReauthRequired { get; } = new(DiscordAccessTokenStatus.ReauthRequired, accessToken: null);

	public static DiscordAccessTokenResult DiscordUnavailable { get; } = new(DiscordAccessTokenStatus.DiscordUnavailable, accessToken: null);

	public DiscordAccessTokenStatus Status { get; }

	public string? AccessToken { get; }

	[MemberNotNullWhen(true, nameof(AccessToken))]
	public bool IsValid => this.Status == DiscordAccessTokenStatus.Valid;

	public static DiscordAccessTokenResult Valid(string accessToken) => new(DiscordAccessTokenStatus.Valid, accessToken);
}
