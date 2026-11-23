// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;

namespace PaperMalKing.Startup.Web;

public static class WebResponseCompressionExtensions
{
	public static IServiceCollection AddWebResponseCompression(this IServiceCollection services)
	{
		services.AddResponseCompression(options =>
		{
			options.EnableForHttps = true;
			options.MimeTypes = [.. ResponseCompressionDefaults.MimeTypes, "application/problem+json"];
		});

		return services;
	}
}
