// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NetCord;
using PaperMalKing.Api;
using PaperMalKing.Common;
using PaperMalKing.Startup.Options;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Guilds;

namespace Tantei.Tests;

public sealed class InviteEndpointTests
{
	private const string SignInPath = "/test/sign-in";

	private const ulong InvitableGuildId = 42UL;

	private const string InvitePath = "/api/guilds/42/invite";

	private static readonly UserGuildsLookupResult InvitableLookup =
		UserGuildsLookupResult.Found([new(InvitableGuildId, "Guild", IconUrl: null, Permissions.ManageGuild)]);

	[Test]
	public async Task SignedOutRequestRedirectsToHomeWithSignedOutError()
	{
		await using var host = await InviteHost.StartAsync(InviteMode.Public, InvitableLookup);

		using var response = await host.GetAsync(InvitePath, sessionCookie: null);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
		await Assert.That(response.Headers.Location?.OriginalString).IsEqualTo("/?error=signed-out&returnUrl=%2Fme");
		await Assert.That(await response.Content.ReadAsStringAsync(CancellationToken.None)).IsEmpty();
	}

	[Test]
	public async Task NotAllowedEligibilityRedirectsToMeWithForbidden()
	{
		await using var host = await InviteHost.StartAsync(InviteMode.Private, InvitableLookup);
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(InvitePath, sessionCookie);

		await AssertRedirectAsync(response, "/me?inviteError=forbidden");
	}

	[Test]
	public async Task GuildMissingFromInvitableListRedirectsToMeWithNotInvitable()
	{
		await using var host = await InviteHost.StartAsync(InviteMode.Public,
			UserGuildsLookupResult.Found([new(InvitableGuildId, "Guild", IconUrl: null, default)]));
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(InvitePath, sessionCookie);

		await AssertRedirectAsync(response, "/me?inviteError=not-invitable");
	}

	[Test]
	[Arguments(InviteMode.Public)]
	[Arguments(InviteMode.SemiPrivate)]
	public async Task ReauthRequiredLookupRedirectsToMeWithReauthRequired(InviteMode mode)
	{
		await using var host = await InviteHost.StartAsync(mode, UserGuildsLookupResult.ReauthRequired);
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(InvitePath, sessionCookie);

		await AssertRedirectAsync(response, "/me?inviteError=reauth-required");
	}

	[Test]
	[Arguments(InviteMode.Public)]
	[Arguments(InviteMode.SemiPrivate)]
	public async Task DiscordUnavailableLookupRedirectsToMeWithDiscordUnavailable(InviteMode mode)
	{
		await using var host = await InviteHost.StartAsync(mode, UserGuildsLookupResult.DiscordUnavailable);
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(InvitePath, sessionCookie);

		await AssertRedirectAsync(response, "/me?inviteError=discord-unavailable");
	}

	[Test]
	[Arguments("abc")]
	[Arguments("-42")]
	[Arguments("+42")]
	[Arguments("18446744073709551616")]
	public async Task MalformedGuildIdRedirectsToMeWithNotInvitable(string guildId)
	{
		await using var host = await InviteHost.StartAsync(InviteMode.Public, InvitableLookup);
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync($"/api/guilds/{guildId}/invite", sessionCookie);

		await AssertRedirectAsync(response, "/me?inviteError=not-invitable");
	}

	[Test]
	public async Task InvitableGuildRedirectsToDiscordAuthorize()
	{
		await using var host = await InviteHost.StartAsync(InviteMode.Public, InvitableLookup);
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(InvitePath, sessionCookie);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
		var location = response.Headers.Location?.OriginalString;
		await Assert.That(location).StartsWith($"{DiscordApiConstants.AuthorizeUrl}?client_id=test-client-id");
		await Assert.That(location).Contains("&guild_id=42&");
	}

	private static async Task AssertRedirectAsync(HttpResponseMessage response, string expectedLocation)
	{
		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
		await Assert.That(response.Headers.Location?.OriginalString).IsEqualTo(expectedLocation);
		await Assert.That(await response.Content.ReadAsStringAsync(CancellationToken.None)).IsEmpty();
	}

	private sealed class FixedUserGuildsProvider(UserGuildsLookupResult result) : IUserGuildsProvider
	{
		public Task<UserGuildsLookupResult> GetGuildsAsync(ulong discordUserId, CancellationToken cancellationToken) => Task.FromResult(result);
	}

	private sealed class NoApplicationOwners : IApplicationOwners
	{
		public bool IsOwner(ulong discordUserId) => false;
	}

	private sealed class InviteHost : IAsyncDisposable
	{
		private readonly KestrelTestHost _host;
		private readonly SqliteConnection _connection;

		private InviteHost(KestrelTestHost host, SqliteConnection connection)
		{
			this._host = host;
			this._connection = connection;
		}

		public static async Task<InviteHost> StartAsync(InviteMode mode, UserGuildsLookupResult lookup)
		{
			var (factory, connection, _) = await SqliteInMemoryDatabase.CreateAsync();

			var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
			builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
			{
				["Discord:ClientId"] = "test-client-id",
				["Discord:ClientSecret"] = "test-client-secret",
				["Web:InviteMode"] = mode.ToString(),
			});
			builder.Services.AddWebAuthentication(builder.Configuration, builder.Environment);
			builder.Services.AddOptions<DiscordOptions>().BindConfiguration(DiscordOptions.Discord);
			builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
			builder.Services.AddSingleton(factory);
			builder.Services.Replace(ServiceDescriptor.Singleton<IApplicationOwners>(new NoApplicationOwners()));
			builder.Services.Replace(ServiceDescriptor.Singleton<IBotGuildPresence>(new FakeBotGuildPresence()));
			builder.Services.Replace(ServiceDescriptor.Singleton<IUserGuildsProvider>(new FixedUserGuildsProvider(lookup)));
			builder.Services.AddSingleton<CreditsProvider>();

			var host = await KestrelTestHost.StartAsync(
				builder,
				static app =>
				{
					app.UseRouting();
					app.UseAuthentication();
					app.UseAuthorization();
					app.MapApiEndpoints();
					app.MapPost(SignInPath, static async context =>
					{
						var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "111")], CookieAuthenticationDefaults.AuthenticationScheme);
						await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
					}).AllowAnonymous();
				},
				static handler =>
				{
					handler.UseCookies = false;
					handler.AllowAutoRedirect = false;
				});
			return new(host, connection);
		}

		public async Task<string> SignInAsync()
		{
			using var response = await this._host.Client.PostAsync(new Uri(SignInPath, UriKind.Relative), content: null, CancellationToken.None);
			response.EnsureSuccessStatusCode();
			var setCookie = response.Headers.GetValues("Set-Cookie").Single();
			return setCookie[..setCookie.IndexOf(';', StringComparison.Ordinal)];
		}

		public async Task<HttpResponseMessage> GetAsync(string path, string? sessionCookie)
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, path);
			if (sessionCookie is not null)
			{
				request.Headers.Add("Cookie", sessionCookie);
			}

			return await this._host.Client.SendAsync(request, CancellationToken.None);
		}

		public async ValueTask DisposeAsync()
		{
			await this._host.DisposeAsync();
			await this._connection.DisposeAsync();
		}
	}
}
