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
using PaperMalKing.Common;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Guilds;

namespace Tantei.Tests;

public sealed class CookieChallengeResponsesTests
{
	private const string SignInPath = "/test/sign-in";

	private const string MissingAssetPath = "/missing.js";

	[Test]
	public async Task SignedOutRequestOutsideApiIsNotFoundWithoutRedirect()
	{
		await using var host = await ChallengeHost.StartAsync();

		using var response = await host.GetAsync(MissingAssetPath, sessionCookie: null);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
		await Assert.That(response.Headers.Location).IsNull();
		await Assert.That(await response.Content.ReadAsStringAsync(CancellationToken.None)).IsEmpty();
	}

	[Test]
	public async Task SignedInUnregisteredRequestOutsideApiIsNotFoundWithoutRedirect()
	{
		await using var host = await ChallengeHost.StartAsync();
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(MissingAssetPath, sessionCookie);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
		await Assert.That(response.Headers.Location).IsNull();
		await Assert.That(await response.Content.ReadAsStringAsync(CancellationToken.None)).IsEmpty();
	}

	[Test]
	public async Task SignedOutApiRequestIsUnauthorizedProblem()
	{
		await using var host = await ChallengeHost.StartAsync();

		using var response = await host.GetAsync("/api/missing", sessionCookie: null);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
		await Assert.That(response.Headers.Location).IsNull();
		await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
		await Assert.That(await response.Content.ReadAsStringAsync(CancellationToken.None)).Contains("\"status\":401");
	}

	private sealed class UnregisteredApplicationOwners : IApplicationOwners
	{
		public bool IsOwner(ulong discordUserId) => false;
	}

	private sealed class ChallengeHost : IAsyncDisposable
	{
		private readonly KestrelTestHost _host;
		private readonly SqliteConnection _connection;

		private ChallengeHost(KestrelTestHost host, SqliteConnection connection)
		{
			this._host = host;
			this._connection = connection;
		}

		public static async Task<ChallengeHost> StartAsync()
		{
			var (factory, connection, _) = await SqliteInMemoryDatabase.CreateAsync();

			var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
			builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
			{
				["Discord:ClientId"] = "test-client-id",
				["Discord:ClientSecret"] = "test-client-secret",
			});
			builder.Services.AddWebAuthentication(builder.Configuration, builder.Environment);
			builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
			builder.Services.AddSingleton(factory);
			builder.Services.Replace(ServiceDescriptor.Singleton<IApplicationOwners>(new UnregisteredApplicationOwners()));
			builder.Services.Replace(ServiceDescriptor.Singleton<IBotGuildPresence>(new FakeBotGuildPresence()));

			var host = await KestrelTestHost.StartAsync(
				builder,
				static app =>
				{
					app.UseRouting();
					app.UseAuthentication();
					app.UseAuthorization();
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
