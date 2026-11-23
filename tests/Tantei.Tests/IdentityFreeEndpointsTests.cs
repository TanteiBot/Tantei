// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PaperMalKing.Api;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Guilds;

namespace Tantei.Tests;

public sealed class IdentityFreeEndpointsTests
{
	private const string SignInPath = "/test/sign-in";

	[Test]
	[Arguments("/api/credits")]
	[Arguments("/api/config")]
	public async Task SignedInRequestToIdentityFreeEndpointSkipsPrincipalValidation(string path)
	{
		await using var host = await ApiHost.StartAsync();
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync(path, sessionCookie);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(host.OwnerLookups).IsEqualTo(0);
	}

	[Test]
	public async Task SignedInRequestToIdentityAwareEndpointValidatesPrincipal()
	{
		await using var host = await ApiHost.StartAsync();
		var sessionCookie = await host.SignInAsync();

		using var response = await host.GetAsync("/api/auth/me", sessionCookie);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(host.OwnerLookups).IsEqualTo(1);
	}

	private sealed class CountingApplicationOwners : IApplicationOwners
	{
		private int _lookups;

		public int Lookups => Volatile.Read(ref this._lookups);

		public bool IsOwner(ulong discordUserId)
		{
			Interlocked.Increment(ref this._lookups);
			return false;
		}

		public void Reset() => Volatile.Write(ref this._lookups, 0);
	}

	private sealed class ApiHost : IAsyncDisposable
	{
		private readonly WebApplication _app;
		private readonly SqliteConnection _connection;
		private readonly CountingApplicationOwners _owners;
		private readonly HttpClientHandler _handler;
		private readonly HttpClient _client;

		private ApiHost(WebApplication app, SqliteConnection connection, CountingApplicationOwners owners, Uri address)
		{
			this._app = app;
			this._connection = connection;
			this._owners = owners;
			this._handler = new() { UseCookies = false, AllowAutoRedirect = false, CheckCertificateRevocationList = true };
			this._client = new(this._handler, disposeHandler: false) { BaseAddress = address };
		}

		public int OwnerLookups => this._owners.Lookups;

		public static async Task<ApiHost> StartAsync()
		{
			var (factory, connection, _) = await SqliteInMemoryDatabase.CreateAsync();
			var owners = new CountingApplicationOwners();

			var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
			builder.WebHost.UseUrls("http://127.0.0.1:0");
			builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
			{
				["Discord:ClientId"] = "test-client-id",
				["Discord:ClientSecret"] = "test-client-secret",
			});
			builder.Services.AddWebAuthentication(builder.Configuration, builder.Environment);
			builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
			builder.Services.AddSingleton(factory);
			builder.Services.Replace(ServiceDescriptor.Singleton<IApplicationOwners>(owners));
			builder.Services.Replace(ServiceDescriptor.Singleton<IBotGuildPresence>(new FakeBotGuildPresence()));
			builder.Services.AddSingleton<CreditsProvider>();

			var app = builder.Build();
			app.Use((context, next) =>
			{
				context.Request.Scheme = Uri.UriSchemeHttps;
				return next(context);
			});
			app.UseRouting();
			app.UseAuthentication();
			app.UseAuthorization();
			app.MapApiEndpoints();
			app.MapPost(SignInPath, static async context =>
			{
				var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "111")], CookieAuthenticationDefaults.AuthenticationScheme);
				await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
			}).AllowAnonymous();

			await app.StartAsync(CancellationToken.None);

			var address = app.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.Single();
			return new(app, connection, owners, new(address));
		}

		public async Task<string> SignInAsync()
		{
			using var response = await this._client.PostAsync(new Uri(SignInPath, UriKind.Relative), content: null, CancellationToken.None);
			response.EnsureSuccessStatusCode();
			var setCookie = response.Headers.GetValues("Set-Cookie").Single();
			this._owners.Reset();
			return setCookie[..setCookie.IndexOf(';', StringComparison.Ordinal)];
		}

		public async Task<HttpResponseMessage> GetAsync(string path, string sessionCookie)
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, path);
			request.Headers.Add("Cookie", sessionCookie);
			return await this._client.SendAsync(request, CancellationToken.None);
		}

		public async ValueTask DisposeAsync()
		{
			this._client.Dispose();
			this._handler.Dispose();
			await this._app.StopAsync(CancellationToken.None);
			await this._app.DisposeAsync();
			await this._connection.DisposeAsync();
		}
	}
}
