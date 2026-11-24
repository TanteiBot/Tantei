// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using PaperMalKing.Startup.Web;

namespace PaperMalKing.Api;

internal static class AuthorizationProblemResponses
{
	private static readonly string[] ProblemContentTypes = ["application/problem+json"];

	[SuppressMessage("Usage", "VSTHRD002:Avoid problematic synchronous waits",
		Justification = "Endpoint conventions are synchronous and run once per endpoint when the endpoint data source is built")]
	public static void Add(EndpointBuilder builder)
	{
		if (builder.Metadata.OfType<IAllowAnonymous>().Any() || builder.Metadata.OfType<SignedOutRedirectMetadata>().Any())
		{
			return;
		}

		var policy = ResolvePolicyAsync(builder).GetAwaiter().GetResult();
		if (policy is null)
		{
			return;
		}

		AddProblemResponse(builder, StatusCodes.Status401Unauthorized);

		if (policy.Requirements.Any(static r => r is not DenyAnonymousAuthorizationRequirement))
		{
			AddProblemResponse(builder, StatusCodes.Status403Forbidden);
		}
	}

	private static async Task<AuthorizationPolicy?> ResolvePolicyAsync(EndpointBuilder builder)
	{
		var policyProvider = builder.ApplicationServices.GetRequiredService<IAuthorizationPolicyProvider>();
		return await AuthorizationPolicy.CombineAsync(policyProvider, builder.Metadata).ConfigureAwait(false) ??
			   await policyProvider.GetFallbackPolicyAsync().ConfigureAwait(false);
	}

	private static void AddProblemResponse(EndpointBuilder builder, int statusCode)
	{
		if (builder.Metadata.OfType<IProducesResponseTypeMetadata>().Any(m => m.StatusCode == statusCode))
		{
			return;
		}

		builder.Metadata.Add(new ProducesResponseTypeMetadata(statusCode, typeof(ProblemDetails), ProblemContentTypes));
	}
}
