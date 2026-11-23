// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;

namespace Tantei.Tests;

internal sealed class KestrelTestHost : IAsyncDisposable
{
	private readonly WebApplication _app;
	private readonly HttpClientHandler _handler;

	private KestrelTestHost(WebApplication app, HttpClientHandler handler, Uri address)
	{
		this._app = app;
		this._handler = handler;
		this.Client = new(this._handler, disposeHandler: false) { BaseAddress = address };
	}

	public HttpClient Client { get; }

	public static async Task<KestrelTestHost> StartAsync(WebApplicationBuilder builder, Action<WebApplication> configureApp, Action<HttpClientHandler> configureHandler)
	{
		builder.WebHost.UseUrls("http://127.0.0.1:0");

		var app = builder.Build();
		app.Use((context, next) =>
		{
			context.Request.Scheme = Uri.UriSchemeHttps;
			return next(context);
		});
		configureApp(app);

		await app.StartAsync(CancellationToken.None);

		var address = app.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.Single();
		var handler = new HttpClientHandler { CheckCertificateRevocationList = true };
		configureHandler(handler);
		return new(app, handler, new(address));
	}

	public async ValueTask DisposeAsync()
	{
		this.Client.Dispose();
		this._handler.Dispose();
		await this._app.StopAsync(CancellationToken.None);
		await this._app.DisposeAsync();
	}
}
