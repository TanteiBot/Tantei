// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NetCord.Gateway.WebSockets;
using NetCord.Hosting.Gateway;
using NetCord.Rest;
using PaperMalKing.Common;
using PaperMalKing.Database;
using PaperMalKing.Startup;
using PaperMalKing.Startup.Services.Background;
using PaperMalKing.Startup.Web;
using PaperMalKing.UpdatesProviders.Base.UpdateProvider;

namespace Tantei.Tests;

[NotInParallel("SerilogStaticLogger")]
public sealed class HostBuilderSmokeTests
{
	private const string DisabledDelay = "-1";
	private const string EnabledDelay = "60000";
	private const int ExpectedProviderCount = 3;
	private const int ExpectedCommandModuleCount = 6;
	private const int MinimumGatewayHandlerCount = 5;
	private const string GatewayHandlerMetadataTypeName = "NetCord.Hosting.IGatewayHandlerMetadata";

	[Test]
	public async Task HostBuilds()
	{
		using var host = CreateHostBuilder(CreateBaseConfiguration(allProvidersEnabled: false)).Build();

		await Assert.That(host).IsNotNull();
	}

	[Test]
	public async Task HostBuildsWithAllProvidersEnabled()
	{
		IServiceCollection? registeredServices = null;
		using var host = CreateHostBuilder(CreateBaseConfiguration(allProvidersEnabled: true))
			.ConfigureServices((_, services) => registeredServices = services)
			.Build();
		host.RegisterTanteiCommandModules();

		var providers = host.Services.GetServices<BaseUpdateProvider>().ToList();
		var commandModules = host.Services.GetServices<ApplicationCommandModuleRegistration>().ToList();
		var gatewayHandlerMetadataCount = registeredServices!.Count(static d =>
			string.Equals(d.ServiceType.FullName, GatewayHandlerMetadataTypeName, StringComparison.Ordinal));

		var gatewayLifecycleHandlerType = registeredServices!.Single(static d =>
			string.Equals(d.ServiceType.Name, "GatewayLifecycleHandler", StringComparison.Ordinal)).ServiceType;

		await Assert.That(providers).Count().IsEqualTo(ExpectedProviderCount);
		await Assert.That(commandModules).Count().IsEqualTo(ExpectedCommandModuleCount);
		await Assert.That(host.Services.GetRequiredService<GuildCacheReadinessCoordinator>()).IsNotNull();
		await Assert.That(host.Services.GetRequiredService(gatewayLifecycleHandlerType)).IsNotNull();
		await Assert.That(gatewayHandlerMetadataCount).IsGreaterThanOrEqualTo(MinimumGatewayHandlerCount);
	}

	[Test]
	public async Task MigrationsRunBeforeOtherHostedServicesStart()
	{
		var dbPath = Path.Join(Path.GetTempPath(), $"tantei-startup-test-{Guid.NewGuid():N}.db");
		try
		{
			var config = CreateBaseConfiguration(allProvidersEnabled: false);
			config["ConnectionStrings:Default"] = $"Data Source={dbPath}";

			var probe = new DatabaseReadyProbeHostedService();

			using var host = CreateHostBuilder(config)
				.ConfigureServices((_, services) =>
				{
					var startupServiceDescriptor = services.Single(static d =>
						d.ServiceType == typeof(IHostedService) &&
						string.Equals(d.ImplementationType?.Name, "OnStartupActionsExecutingService", StringComparison.Ordinal));

					for (var i = services.Count - 1; i >= 0; i--)
					{
						if (services[i].ServiceType == typeof(IHostedService) && !ReferenceEquals(services[i], startupServiceDescriptor))
						{
							services.RemoveAt(i);
						}
					}

					services.Insert(0, ServiceDescriptor.Singleton<IHostedService>(provider =>
					{
						probe.Initialize(provider.GetRequiredService<IDbContextFactory<DatabaseContext>>());
						return probe;
					}));
				})
				.Build();

			var hostedServices = host.Services.GetServices<IHostedService>().ToList();
			await Assert.That(hostedServices[1]).IsAssignableTo<IHostedLifecycleService>();

			await host.StartAsync();
			try
			{
				await Assert.That(probe.GuildCountOnStart).IsEqualTo(0);
			}
			finally
			{
				await host.StopAsync();
			}
		}
		finally
		{
			Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
			if (File.Exists(dbPath))
			{
				File.Delete(dbPath);
			}
		}
	}

	[Test]
	public async Task HostStartsCleanlyWhenDiscordGatewayAndRestAreUnreachable()
	{
		var dbPath = Path.Join(Path.GetTempPath(), $"tantei-offline-startup-test-{Guid.NewGuid():N}.db");
		try
		{
			var config = CreateBaseConfiguration(allProvidersEnabled: false);
			config["ConnectionStrings:Default"] = $"Data Source={dbPath}";
			config["Discord:Token"] = $"{Convert.ToBase64String("123456789012345678"u8)}.test.token";

			using var host = CreateHostBuilder(config)
				.ConfigureServices((_, services) =>
				{
					services.Configure<GatewayClientOptions>(options =>
					{
						options.WebSocketConnectionProvider = new FailingWebSocketConnectionProvider();
						options.RestClientConfiguration = new RestClientConfiguration
						{
							RequestHandler = new RestRequestHandler(new FailingHttpMessageHandler()),
						};
					});
				})
				.Build();

			host.RegisterTanteiCommandModules();

			await host.StartAsync();
			try
			{
				var dbFactory = host.Services.GetRequiredService<IDbContextFactory<DatabaseContext>>();
				await using var db = dbFactory.CreateDbContext();
				var guildCount = db.DiscordGuilds.AsNoTracking().Count();
				await Assert.That(guildCount).IsEqualTo(0);
			}
			finally
			{
				await host.StopAsync();
			}
		}
		finally
		{
			Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
			if (File.Exists(dbPath))
			{
				File.Delete(dbPath);
			}
		}
	}

	private sealed class FailingWebSocketConnectionProvider : IWebSocketConnectionProvider
	{
		public IWebSocketConnection CreateConnection()
		{
			return new FailingWebSocketConnection();
		}
	}

	private sealed class FailingWebSocketConnection : IWebSocketConnection
	{
		public string? CloseStatusDescription => null;

		public int? CloseStatus => null;

		public ValueTask OpenAsync(Uri uri, CancellationToken cancellationToken = default)
		{
			throw new HttpRequestException("Name or service not known (gateway.discord.gg:443)");
		}

		public ValueTask<WebSocketConnectionReceiveResult> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			throw new NotSupportedException();
		}

		public ValueTask SendAsync(ReadOnlyMemory<byte> buffer, WebSocketMessageType messageType, WebSocketMessageFlags messageFlags, CancellationToken cancellationToken = default)
		{
			throw new NotSupportedException();
		}

		public ValueTask CloseAsync(int closeStatus, string? closeStatusDescription, CancellationToken cancellationToken = default)
		{
			return ValueTask.CompletedTask;
		}

		public void Abort()
		{
		}

		public void Dispose()
		{
		}
	}

	private sealed class FailingHttpMessageHandler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			throw new HttpRequestException("Name or service not known (discord.com:443)");
		}
	}

	private sealed class DatabaseReadyProbeHostedService : IHostedService
	{
		private IDbContextFactory<DatabaseContext>? _dbContextFactory;

		public int? GuildCountOnStart { get; private set; }

		public void Initialize(IDbContextFactory<DatabaseContext> dbContextFactory)
		{
			this._dbContextFactory = dbContextFactory;
		}

		[SuppressMessage("Roslynator", "RCS1261:Resource can be disposed asynchronously", Justification = "Sqlite does not support async")]
		public Task StartAsync(CancellationToken cancellationToken)
		{
			using var db = this._dbContextFactory!.CreateDbContext();
			this.GuildCountOnStart = db.DiscordGuilds.AsNoTracking().Count();
			return Task.CompletedTask;
		}

		public Task StopAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}
	}

	private static Dictionary<string, string?> CreateBaseConfiguration(bool allProvidersEnabled)
	{
		var config = new Dictionary<string, string?>(StringComparer.Ordinal)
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
			["Otlp:IsEnabled"] = "false",
			["Otlp:IngestionUrl"] = "http://localhost",
			["MyAnimeList:DelayBetweenChecksInMilliseconds"] = allProvidersEnabled ? EnabledDelay : DisabledDelay,
			["Shikimori:DelayBetweenChecksInMilliseconds"] = allProvidersEnabled ? EnabledDelay : DisabledDelay,
			["AniList:DelayBetweenChecksInMilliseconds"] = allProvidersEnabled ? EnabledDelay : DisabledDelay,
			["Web:CookieLifetimeInDays"] = "30",
		};

		if (allProvidersEnabled)
		{
			config["MyAnimeList:AmountOfRequests"] = "1";
			config["MyAnimeList:PeriodInMilliseconds"] = "1000";
			config["MyAnimeList:ClientId"] = "smoke-test-mal-client-id";
			config["Shikimori:ShikimoriAppName"] = "smoke-test-shiki-app";
		}

		return config;
	}

	private static IHostBuilder CreateHostBuilder(Dictionary<string, string?> configuration)
	{
		return Host.CreateDefaultBuilder()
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
}
