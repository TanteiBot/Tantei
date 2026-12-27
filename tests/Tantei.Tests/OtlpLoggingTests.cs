// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PaperMalKing.Startup;
using PaperMalKing.Startup.Web;

namespace Tantei.Tests;

[NotInParallel("SerilogStaticLogger")]
public sealed class OtlpLoggingTests
{
	private const string DisabledDelay = "-1";
	private const string OtlpIsEnabledKey = "Otlp:IsEnabled";
	private const string OtlpIngestionUrlKey = "Otlp:IngestionUrl";
	private const int TestGuildScopeId = 987654;
	private const int TestChapterNumber = 42;
	private const int TimeoutSeconds = 10;

	private static readonly Action<ILogger, string, int, Exception?> LogTrackedEntryMessage =
		LoggerMessage.Define<string, int>(LogLevel.Information, new EventId(1, nameof(LogTrackedEntryMessage)), "Tracked {Title} at chapter {Chapter}");

	private static readonly Action<ILogger, Exception?> LogHeaderMessage =
		LoggerMessage.Define(LogLevel.Information, new EventId(2, nameof(LogHeaderMessage)), "Header test message");

	private static readonly Action<ILogger, Exception?> LogOfflineMessage =
		LoggerMessage.Define(LogLevel.Warning, new EventId(3, nameof(LogOfflineMessage)), "Offline VictoriaLogs test message");

	[Test]
	public async Task OtlpExportsStructuredProtobufLogsWithVictoriaLogsHeaders()
	{
		await using var collector = await CaptureOtlpServer.StartAsync();
		var endpoint = $"{collector.BaseUrl}/insert/opentelemetry/v1/logs";

		var config = CreateBaseConfiguration();
		config[OtlpIsEnabledKey] = "true";
		config[OtlpIngestionUrlKey] = endpoint;

		using (var host = CreateHostBuilder(config, Environments.Production).Build())
		{
			var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Tantei.OtlpTest");
			using (logger.BeginScope(new Dictionary<string, object>(1, StringComparer.Ordinal) { ["GuildScopeId"] = TestGuildScopeId }))
			{
				LogTrackedEntryMessage(logger, "Frieren", TestChapterNumber, null);
			}
		}

		var request = await collector.WaitForRequestAsync(TimeSpan.FromSeconds(TimeoutSeconds));

		await Assert.That(request.Method).IsEqualTo("POST");
		await Assert.That(request.Path).IsEqualTo("/insert/opentelemetry/v1/logs");
		await Assert.That(request.Headers.GetValueOrDefault("content-type")).IsEqualTo("application/x-protobuf");
		await Assert.That(request.Headers.GetValueOrDefault("vl-stream-fields")).IsEqualTo("service.name,host.name");

		var payload = Encoding.UTF8.GetString(request.Body);
		await Assert.That(payload).Contains("service.name");
		await Assert.That(payload).Contains("tantei");
		await Assert.That(payload).Contains("host.name");
		await Assert.That(payload).Contains(Environment.MachineName);
		await Assert.That(payload).Contains("deployment.environment.name");
		await Assert.That(payload).Contains(Environments.Production);
		await Assert.That(payload).Contains("Tracked Frieren at chapter 42");
		await Assert.That(payload).Contains("GuildScopeId");
		await Assert.That(payload).Contains("Tantei.OtlpTest");
	}

	[Test]
	public async Task OtlpAdditionalHeadersMergeWithDefaultVictoriaLogsHeader()
	{
		await using var collector = await CaptureOtlpServer.StartAsync();
		var endpoint = $"{collector.BaseUrl}/insert/opentelemetry/v1/logs";

		var config = CreateBaseConfiguration();
		config[OtlpIsEnabledKey] = "true";
		config[OtlpIngestionUrlKey] = endpoint;
		config["Otlp:AdditionalHeaders:X-Custom-Token"] = "secret-value";

		using (var host = CreateHostBuilder(config, Environments.Production).Build())
		{
			var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Tantei.OtlpHeadersTest");
			LogHeaderMessage(logger, null);
		}

		var request = await collector.WaitForRequestAsync(TimeSpan.FromSeconds(TimeoutSeconds));

		await Assert.That(request.Headers.GetValueOrDefault("vl-stream-fields")).IsEqualTo("service.name,host.name");
		await Assert.That(request.Headers.GetValueOrDefault("x-custom-token")).IsEqualTo("secret-value");
	}

	[Test]
	public async Task OtlpAdditionalHeadersCanOverrideVictoriaLogsStreamFields()
	{
		await using var collector = await CaptureOtlpServer.StartAsync();
		var endpoint = $"{collector.BaseUrl}/insert/opentelemetry/v1/logs";

		var config = CreateBaseConfiguration();
		config[OtlpIsEnabledKey] = "true";
		config[OtlpIngestionUrlKey] = endpoint;
		config["Otlp:AdditionalHeaders:VL-Stream-Fields"] = "service.name";

		using (var host = CreateHostBuilder(config, Environments.Production).Build())
		{
			var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Tantei.OtlpOverrideTest");
			LogHeaderMessage(logger, null);
		}

		var request = await collector.WaitForRequestAsync(TimeSpan.FromSeconds(TimeoutSeconds));

		await Assert.That(request.Headers.GetValueOrDefault("vl-stream-fields")).IsEqualTo("service.name");
	}

	[Test]
	public async Task OtlpUnreachableEndpointDoesNotFailHostLifecycle()
	{
		int closedPort;
		using (var listener = new TcpListener(IPAddress.Loopback, 0))
		{
			listener.Start();
			closedPort = ((IPEndPoint)listener.LocalEndpoint).Port;
			listener.Stop();
		}

		var config = CreateBaseConfiguration();
		config[OtlpIsEnabledKey] = "true";
		config[OtlpIngestionUrlKey] = $"http://127.0.0.1:{closedPort.ToString(CultureInfo.InvariantCulture)}/insert/opentelemetry/v1/logs";

		using var host = CreateHostBuilder(config, Environments.Production).Build();
		var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Tantei.OtlpOfflineTest");
		LogOfflineMessage(logger, null);

		await Assert.That(host).IsNotNull();
	}

	[Test]
	public async Task OtlpEmptyEndpointWithIsEnabledTrueBuildsCleanly()
	{
		var config = CreateBaseConfiguration();
		config[OtlpIsEnabledKey] = "true";
		config[OtlpIngestionUrlKey] = string.Empty;

		using var host = CreateHostBuilder(config, Environments.Production).Build();

		await Assert.That(host).IsNotNull();
	}

	private static Dictionary<string, string?> CreateBaseConfiguration()
	{
		return new Dictionary<string, string?>(StringComparer.Ordinal)
		{
			["ConnectionStrings:Default"] = "Data Source=:memory:",
			["Discord:Token"] = "smoke-test-token",
			["Discord:ClientId"] = "smoke-test-client-id",
			["Discord:ClientSecret"] = "smoke-test-client-secret",
			["Discord:Activities:0:ActivityType"] = "Playing",
			["Discord:Activities:0:PresenceText"] = "smoke test",
			["Discord:Activities:0:TimeToBeDisplayedInMilliseconds"] = "1000",
			["Discord:Activities:0:Status"] = "Online",
			["Seq:IsEnabled"] = "false",
			["Seq:IngestionUrl"] = "http://localhost",
			["Seq:ApiKey"] = "smoke-test",
			["MyAnimeList:DelayBetweenChecksInMilliseconds"] = DisabledDelay,
			["Shikimori:DelayBetweenChecksInMilliseconds"] = DisabledDelay,
			["AniList:DelayBetweenChecksInMilliseconds"] = DisabledDelay,
			["Web:CookieLifetimeInDays"] = "30",
		};
	}

	private static IHostBuilder CreateHostBuilder(Dictionary<string, string?> configuration, string environmentName)
	{
		return Host.CreateDefaultBuilder()
			.UseEnvironment(environmentName)
			.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(configuration))
			.ConfigureServices((context, services) =>
			{
				services.AddWebAuthentication(context.Configuration, context.HostingEnvironment);
				services.TryAddSingleton<EndpointDataSource>(new CompositeEndpointDataSource([]));
			})
			.UseDefaultServiceProvider(o =>
			{
				o.ValidateOnBuild = true;
				o.ValidateScopes = true;
			})
			.ConfigureBotServices()
			.ConfigureBotHost();
	}

	private sealed record CapturedRequest(string Method, string Path, Dictionary<string, string> Headers, byte[] Body);

	private sealed class CaptureOtlpServer : IAsyncDisposable
	{
		private readonly WebApplication _app;
		private readonly TaskCompletionSource<CapturedRequest> _firstRequest;

		private CaptureOtlpServer(WebApplication app, string baseUrl, TaskCompletionSource<CapturedRequest> firstRequest)
		{
			this._app = app;
			this.BaseUrl = baseUrl;
			this._firstRequest = firstRequest;
		}

		public string BaseUrl { get; }

		public static async Task<CaptureOtlpServer> StartAsync()
		{
			var firstRequest = new TaskCompletionSource<CapturedRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
			var builder = WebApplication.CreateSlimBuilder();
			builder.Logging.ClearProviders();
			builder.WebHost.UseUrls("http://127.0.0.1:0");

			var app = builder.Build();
			app.Run(async context =>
			{
				await using var bodyStream = new MemoryStream();
				await context.Request.Body.CopyToAsync(bodyStream, context.RequestAborted);
				var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (var header in context.Request.Headers)
				{
					headers[header.Key] = header.Value.ToString();
				}

				firstRequest.TrySetResult(new CapturedRequest(
					context.Request.Method,
					context.Request.Path.Value ?? string.Empty,
					headers,
					bodyStream.ToArray()));

				context.Response.StatusCode = StatusCodes.Status200OK;
			});

			await app.StartAsync(CancellationToken.None);
			var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;
			var baseUrl = addresses.First();
			return new CaptureOtlpServer(app, baseUrl, firstRequest);
		}

		public Task<CapturedRequest> WaitForRequestAsync(TimeSpan timeout)
		{
			return this._firstRequest.Task.WaitAsync(timeout, CancellationToken.None);
		}

		public async ValueTask DisposeAsync()
		{
			await this._app.StopAsync(CancellationToken.None);
			await this._app.DisposeAsync();
		}
	}
}
