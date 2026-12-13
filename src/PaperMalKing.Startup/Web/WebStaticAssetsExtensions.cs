// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticAssets;

namespace PaperMalKing.Startup.Web;

public static class WebStaticAssetsExtensions
{
	public const string ImmutableCacheControl = "max-age=31536000, immutable";

	private const string ViteAssetsRoutePrefix = "assets/";

	public static StaticAssetsEndpointConventionBuilder WithImmutableViteAssets(this StaticAssetsEndpointConventionBuilder builder)
	{
		builder.Add(static endpoint =>
		{
			var descriptor = endpoint.Metadata.OfType<StaticAssetDescriptor>().FirstOrDefault();
			if (descriptor?.Route.StartsWith(ViteAssetsRoutePrefix, StringComparison.Ordinal) != true || endpoint.RequestDelegate is not { } next)
			{
				return;
			}

			endpoint.RequestDelegate = context =>
			{
				context.Response.OnStarting(
					static state =>
					{
						var response = (HttpResponse)state;
						if (response.StatusCode == StatusCodes.Status200OK)
						{
							response.Headers.CacheControl = ImmutableCacheControl;
						}

						return Task.CompletedTask;
					},
					context.Response);
				return next(context);
			};
		});

		return builder;
	}
}
