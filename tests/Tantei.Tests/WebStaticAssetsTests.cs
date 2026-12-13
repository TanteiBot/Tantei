// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using PaperMalKing.Startup.Web;

namespace Tantei.Tests;

public sealed class WebStaticAssetsTests
{
	private const string ViteAssetPath = "assets/index-AbC123xY.js";

	private const string IndexHtmlPath = "index.html";

	private const string IndexHtml = "<!doctype html><html><body><div id=\"app\"></div></body></html>";

	private static readonly string Script = $"console.log('{string.Concat(Enumerable.Repeat("license", 400))}');";

	[Test]
	[Arguments("identity")]
	[Arguments("zstd")]
	public async Task ViteAssetIsServedAsImmutable(string encoding)
	{
		await using var host = await StartHostAsync();

		using var response = await GetAsync(host, "/" + ViteAssetPath, encoding);

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(response.Headers.CacheControl?.ToString()).IsEqualTo(WebStaticAssetsExtensions.ImmutableCacheControl);
	}

	[Test]
	public async Task ViteAssetWithoutPrecompressedVariantIsCompressedOnTheFly()
	{
		await using var host = await StartHostAsync();

		using var response = await GetAsync(host, "/" + ViteAssetPath, "zstd");

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(response.Content.Headers.ContentEncoding).IsEquivalentTo(["zstd"]);
	}

	[Test]
	[Arguments("/")]
	[Arguments("/index.html")]
	[Arguments("/users/1")]
	public async Task IndexHtmlIsNotImmutable(string path)
	{
		await using var host = await StartHostAsync();

		using var response = await GetAsync(host, path, "identity");

		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("text/html");
		await Assert.That(response.Headers.CacheControl?.ToString()).IsEqualTo("no-cache");
	}

	private static async Task<KestrelTestHost> StartHostAsync()
	{
		var root = Directory.CreateTempSubdirectory("tantei-static-assets-");
		var webRoot = root.CreateSubdirectory("wwwroot");
		webRoot.CreateSubdirectory("assets");
		await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, ViteAssetPath), Script);
		await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, IndexHtmlPath), IndexHtml);

		var manifestPath = Path.Combine(root.FullName, "Tantei.Tests.staticwebassets.endpoints.json");
		var manifest = new JsonObject
		{
			["Version"] = 1,
			["ManifestType"] = "Publish",
			["Endpoints"] = new JsonArray(
				Endpoint(ViteAssetPath, ViteAssetPath, "text/javascript", Script, order: null),
				Endpoint(IndexHtmlPath, IndexHtmlPath, "text/html", IndexHtml, order: null),
				Endpoint("{**fallback:nonfile}", IndexHtmlPath, "text/html", IndexHtml, order: int.MaxValue)),
		};
		await File.WriteAllTextAsync(manifestPath, manifest.ToJsonString());

		var builder = WebApplication.CreateBuilder(new WebApplicationOptions
		{
			EnvironmentName = "Testing",
			ContentRootPath = root.FullName,
			WebRootPath = webRoot.FullName,
		});
		builder.Services.AddWebResponseCompression();

		return await KestrelTestHost.StartAsync(
			builder,
			app =>
			{
				app.UseResponseCompression();
				app.UseRouting();
				app.MapStaticAssets(manifestPath).WithImmutableViteAssets();
			},
			static handler => handler.AutomaticDecompression = DecompressionMethods.None,
			onDisposed: () => root.Delete(recursive: true));
	}

	private static JsonObject Endpoint(string route, string assetFile, string contentType, string content, int? order)
	{
		var endpoint = new JsonObject
		{
			["Route"] = route,
			["AssetFile"] = assetFile,
			["Selectors"] = new JsonArray(),
			["ResponseHeaders"] = new JsonArray(
				Header("Cache-Control", "no-cache"),
				Header("Content-Length", Encoding.UTF8.GetByteCount(content).ToString(CultureInfo.InvariantCulture)),
				Header("Content-Type", contentType),
				Header("ETag", "\"" + assetFile.GetHashCode(StringComparison.Ordinal).ToString(CultureInfo.InvariantCulture) + "\""),
				Header("Last-Modified", "Tue, 24 Nov 2026 00:00:00 GMT")),
			["EndpointProperties"] = new JsonArray(),
		};
		if (order is { } value)
		{
			endpoint["Order"] = value.ToString(CultureInfo.InvariantCulture);
		}

		return endpoint;
	}

	private static JsonObject Header(string name, string value) => new() { ["Name"] = name, ["Value"] = value };

	private static async Task<HttpResponseMessage> GetAsync(KestrelTestHost host, string path, string encoding)
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, path);
		request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
		return await host.Client.SendAsync(request, CancellationToken.None);
	}
}
