// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using NetCord.Rest;
using PaperMalKing.Api.Contracts.Responses;
using PaperMalKing.Startup.Options;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Guilds;
using PaperMalKing.Startup.Web.Tokens;

namespace PaperMalKing.Api;

internal static class GuildEndpoints
{
	public static IEndpointRouteBuilder MapGuildEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var group = endpoints.MapGroup("/guilds").WithTags("Guilds");

		group.MapGet("/manageable", Ok<IReadOnlyList<ManageableGuildResponse>> (HttpContext context, GuildQueryService guildQueryService) =>
		{
			var discordUserId = ParseUserId(context);
			var guilds = guildQueryService.GetManageableGuilds(discordUserId);
			return TypedResults.Ok<IReadOnlyList<ManageableGuildResponse>>(
				[.. guilds.Select(g => new ManageableGuildResponse(g.GuildId.ToString(CultureInfo.InvariantCulture), g.Name, g.IconUrl))]);
		}).WithName("GetManageableGuilds");

		group.MapGet("/invitable",
			async Task<Ok<InvitableGuildsResponse>> (HttpContext context,
													GuildQueryService guildQueryService,
													InviteAuthorization inviteAuthorization,
													IUserGuildsProvider userGuildsProvider) =>
			{
				var eligibility = await inviteAuthorization.GetEligibilityAsync(context.User, context.RequestAborted);
				if (eligibility != InviteEligibility.Allowed)
				{
					return TypedResults.Ok(new InvitableGuildsResponse(eligibility, []));
				}

				var discordUserId = ParseUserId(context);
				var lookup = await userGuildsProvider.GetGuildsAsync(discordUserId, context.RequestAborted);
				if (lookup.Status != UserGuildsLookupStatus.Found)
				{
					var failure = lookup.Status == UserGuildsLookupStatus.ReauthRequired
						? InviteEligibility.ReauthRequired
						: InviteEligibility.DiscordUnavailable;
					return TypedResults.Ok(new InvitableGuildsResponse(failure, []));
				}

				var guilds = guildQueryService.GetInvitableGuilds(lookup.Guilds);
				return TypedResults.Ok(new InvitableGuildsResponse(InviteEligibility.Allowed,
					[.. guilds.Select(g => new InvitableGuildResponse(g.GuildId.ToString(CultureInfo.InvariantCulture), g.Name, g.IconUrl))]));
			}).RequireAuthorization(TanteiPolicies.SignedIn)
			  .WithName("GetInvitableGuilds");

		group.MapGet("/{guildId}/invite",
			async Task<RedirectHttpResult> (HttpContext context,
											string guildId,
											GuildQueryService guildQueryService,
											InviteAuthorization inviteAuthorization,
											IUserGuildsProvider userGuildsProvider,
											IOptions<DiscordOptions> discordOptions) =>
			{
				if (!ulong.TryParse(guildId, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedGuildId))
				{
					return TypedResults.Redirect(InviteRedirects.NotInvitable);
				}

				var eligibility = await inviteAuthorization.GetEligibilityAsync(context.User, context.RequestAborted);
				if (eligibility != InviteEligibility.Allowed)
				{
					return TypedResults.Redirect(eligibility switch
					{
						InviteEligibility.ReauthRequired => InviteRedirects.ReauthRequired,
						InviteEligibility.DiscordUnavailable => InviteRedirects.DiscordUnavailable,
						_ => InviteRedirects.Forbidden,
					});
				}

				var discordUserId = ParseUserId(context);
				var lookup = await userGuildsProvider.GetGuildsAsync(discordUserId, context.RequestAborted);
				var failure = lookup.Status switch
				{
					UserGuildsLookupStatus.ReauthRequired => InviteRedirects.ReauthRequired,
					UserGuildsLookupStatus.DiscordUnavailable => InviteRedirects.DiscordUnavailable,
					_ when guildQueryService.GetInvitableGuilds(lookup.Guilds).All(g => g.GuildId != parsedGuildId) => InviteRedirects.NotInvitable,
					_ => null,
				};
				if (failure is not null)
				{
					return TypedResults.Redirect(failure);
				}

				var clientId = Uri.EscapeDataString(discordOptions.Value.ClientId);
				return TypedResults.Redirect($"{DiscordApiConstants.AuthorizeUrl}?client_id={clientId}" +
											 $"&scope={DiscordApiConstants.InviteScopes}&permissions={DiscordApiConstants.InvitePermissions}" +
											 $"&guild_id={parsedGuildId.ToString(CultureInfo.InvariantCulture)}&disable_guild_select=true");
			}).RequireAuthorization(TanteiPolicies.SignedIn)
			  .RedirectSignedOutTo(InviteRedirects.SignedOut)
			  .Produces(StatusCodes.Status302Found)
			  .WithName("InviteToGuild");

		group.MapPost("/refresh", async Task<Results<NoContent, ProblemHttpResult>> (HttpContext context,
																						 DiscordTokenRefreshService tokenRefreshService,
																						 DiscordUserGuildsClient guildsClient,
																						 UserGuildsCache cache) =>
		{
			var discordUserId = ParseUserId(context);
			var token = await tokenRefreshService.GetValidAccessTokenAsync(discordUserId, context.RequestAborted);
			if (!token.IsValid)
			{
				return token.Status == DiscordAccessTokenStatus.ReauthRequired
					? TypedResults.Problem(detail: "The stored Discord authorization is no longer valid, sign in again.",
										   statusCode: StatusCodes.Status401Unauthorized,
										   title: "Unauthorized")
					: DiscordUnreachableProblem();
			}

			IReadOnlyList<DiscordPartialGuild> guilds;
			try
			{
				guilds = await guildsClient.GetGuildsAsync(token.AccessToken, context.RequestAborted);
			}
			catch (Exception ex) when ((ex is RestException or RestRateLimitedException or HttpRequestException or TaskCanceledException or JsonException) &&
										!context.RequestAborted.IsCancellationRequested)
			{
				return DiscordUnreachableProblem();
			}

			cache.Set(discordUserId, guilds);
			return TypedResults.NoContent();
		}).RequireAuthorization(TanteiPolicies.SignedIn)
		  .ProducesProblem(StatusCodes.Status401Unauthorized)
		  .ProducesProblem(StatusCodes.Status502BadGateway)
		  .WithName("RefreshGuilds");

		return endpoints;
	}

	private static ProblemHttpResult DiscordUnreachableProblem()
		=> TypedResults.Problem(detail: "Discord could not be reached while refreshing the guild list.",
								statusCode: (int)HttpStatusCode.BadGateway,
								title: "Bad Gateway");

	private static ulong ParseUserId(HttpContext context)
		=> ulong.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);
}
