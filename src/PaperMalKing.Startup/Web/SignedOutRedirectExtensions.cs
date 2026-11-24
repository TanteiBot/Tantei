// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Builder;

namespace PaperMalKing.Startup.Web;

public static class SignedOutRedirectExtensions
{
	public static TBuilder RedirectSignedOutTo<TBuilder>(this TBuilder builder, string location)
		where TBuilder : IEndpointConventionBuilder
		=> builder.WithMetadata(new SignedOutRedirectMetadata(location));
}
