// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PaperMalKing.Startup.Web;

namespace Tantei.Tests;

public sealed class WebResponseCompressionTests
{
	private static readonly string Payload = string.Concat(Enumerable.Repeat("{\"name\":\"license\",\"version\":\"1.0.0\"},", 200));

	[Test]
	[Arguments("zstd")]
	[Arguments("br")]
	[Arguments("gzip")]
	public async Task JsonApiResponseOverHttpsIsCompressedWithNegotiatedEncoding(string encoding)
	{
		await using var host = await CompressionHost.StartAsync();

		using var response = await host.GetAsync("/api/json", encoding);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(response.Content.Headers.ContentEncoding).IsEquivalentTo([encoding]);
	}

	[Test]
	public async Task ProblemDetailsResponseIsCompressed()
	{
		await using var host = await CompressionHost.StartAsync();

		using var response = await host.GetAsync("/api/problem", "zstd");

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
		await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
		await Assert.That(response.Content.Headers.ContentEncoding).IsEquivalentTo(["zstd"]);
	}

	[Test]
	public async Task StaticFileServedBeforeCompressionIsNotCompressed()
	{
		await using var host = await CompressionHost.StartAsync();

		using var response = await host.GetAsync("/assets/index.js", "zstd");

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(response.Content.Headers.ContentEncoding).IsEmpty();
	}

	private sealed class CompressionHost : IAsyncDisposable
	{
		private readonly KestrelTestHost _host;
		private readonly DirectoryInfo _webRoot;

		private CompressionHost(KestrelTestHost host, DirectoryInfo webRoot)
		{
			this._host = host;
			this._webRoot = webRoot;
		}

		[SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The returned CompressionHost owns the Kestrel host")]
		public static async Task<CompressionHost> StartAsync()
		{
			var webRoot = Directory.CreateTempSubdirectory("tantei-compression-");
			webRoot.CreateSubdirectory("assets");
			await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "assets", "index.js"), $"console.log('{Payload}');");

			var builder = WebApplication.CreateBuilder(new WebApplicationOptions
			{
				EnvironmentName = "Testing",
				WebRootPath = webRoot.FullName,
			});
			builder.Services.AddProblemDetails();
			builder.Services.AddWebResponseCompression();

			var host = await KestrelTestHost.StartAsync(
				builder,
				static app =>
				{
					app.UseStaticFiles();
					app.UseResponseCompression();
					app.UseRouting();
					app.MapGet("/api/json", static () => TypedResults.Text(Payload, "application/json"));
					app.MapGet("/api/problem", static () => TypedResults.Problem(Payload, statusCode: StatusCodes.Status400BadRequest));
				},
				static handler => handler.AutomaticDecompression = DecompressionMethods.None);
			return new(host, webRoot);
		}

		public async Task<HttpResponseMessage> GetAsync(string path, string encoding)
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, path);
			request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
			return await this._host.Client.SendAsync(request, CancellationToken.None);
		}

		public async ValueTask DisposeAsync()
		{
			await this._host.DisposeAsync();
			this._webRoot.Delete(recursive: true);
		}
	}
}
