// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NetCord.Hosting.Gateway;
using PaperMalKing.Common;
using PaperMalKing.Startup;
using PaperMalKing.Startup.Services.Background;
using PaperMalKing.Startup.Web;
using PaperMalKing.UpdatesProviders.Base.UpdateProvider;

namespace Tantei.Tests;

public sealed class HostBuilderSmokeTests
{
	private const string DisabledDelay = "-1";
	private const string EnabledDelay = "60000";
	private const int ExpectedProviderCount = 3;
	private const int ExpectedCommandModuleCount = 6;

	[Test]
	public async Task HostBuilds()
	{
		using var host = CreateHostBuilder(CreateBaseConfiguration(allProvidersEnabled: false)).Build();

		await Assert.That(host).IsNotNull();
	}

	[Test]
	public async Task HostBuildsWithAllProvidersEnabled()
	{
		using var host = CreateHostBuilder(CreateBaseConfiguration(allProvidersEnabled: true)).Build();
		host.RegisterTanteiCommandModules();

		var providers = host.Services.GetServices<BaseUpdateProvider>().ToList();
		var commandModules = host.Services.GetServices<ApplicationCommandModuleRegistration>().ToList();
		var readyHandlers = host.Services.GetServices<IReadyGatewayHandler>().ToList();
		var guildCreateHandlers = host.Services.GetServices<IGuildCreateGatewayHandler>().ToList();
		var guildDeleteHandlers = host.Services.GetServices<IGuildDeleteGatewayHandler>().ToList();
		var resumeHandlers = host.Services.GetServices<IResumeGatewayHandler>().ToList();
		var disconnectHandlers = host.Services.GetServices<IDisconnectGatewayHandler>().ToList();
		var guildUserRemoveHandlers = host.Services.GetServices<IGuildUserRemoveGatewayHandler>().ToList();
		var interactionCreateHandlers = host.Services.GetServices<IInteractionCreateGatewayHandler>().ToList();

		await Assert.That(providers).Count().IsEqualTo(ExpectedProviderCount);
		await Assert.That(commandModules).Count().IsEqualTo(ExpectedCommandModuleCount);
		await Assert.That(readyHandlers.Select(static h => h.GetType())).Contains(typeof(GuildCacheReadinessCoordinator));
		await Assert.That(readyHandlers.Select(static h => h.GetType().Name)).Contains("GatewayLifecycleHandler");
		await Assert.That(guildCreateHandlers.Select(static h => h.GetType())).Contains(typeof(GuildCacheReadinessCoordinator));
		await Assert.That(guildDeleteHandlers.Select(static h => h.GetType())).Contains(typeof(GuildCacheReadinessCoordinator));
		await Assert.That(resumeHandlers.Select(static h => h.GetType().Name)).Contains("GatewayLifecycleHandler");
		await Assert.That(disconnectHandlers.Select(static h => h.GetType().Name)).Contains("GatewayLifecycleHandler");
		await Assert.That(guildDeleteHandlers.Count).IsEqualTo(1);
		await Assert.That(guildUserRemoveHandlers).IsEmpty();
		await Assert.That(interactionCreateHandlers.Select(static h => h.GetType().Name)).Contains("SearchPickerComponentHandler");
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
