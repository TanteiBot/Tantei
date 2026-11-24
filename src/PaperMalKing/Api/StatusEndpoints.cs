// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Http.HttpResults;
using PaperMalKing.Api.Contracts.Responses;
using PaperMalKing.UpdatesProviders.Base.UpdateProvider;

namespace PaperMalKing.Api;

internal static class StatusEndpoints
{
	public static RouteGroupBuilder MapStatusEndpoints(this RouteGroupBuilder api)
	{
		var group = api.MapGroup("/status").WithTags("Status");

		group.MapGet("/update-times", Ok<UpdateProviderStatusResponse[]> (IEnumerable<BaseUpdateProvider> updateProviders, TimeProvider timeProvider) => TypedResults.Ok(updateProviders.Select(up =>
		{
			var now = timeProvider.GetUtcNow();
			return new UpdateProviderStatusResponse(up.Name, up.IsUpdateInProgress, up.DateTimeOfNextUpdate > now ? up.DateTimeOfNextUpdate - now : null);
		}).ToArray())).WithName("GetUpdateTimes");

		group.MapGet("/ping", Ok<PingResponse> (TimeProvider timeProvider) => TypedResults.Ok(new PingResponse("pong", timeProvider.GetUtcNow())))
			 .AllowAnonymous()
			 .ShortCircuit()
			 .WithName("Ping");

		return api;
	}
}