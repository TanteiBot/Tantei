// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaperMalKing.MyAnimeList.UpdateProvider.Installer;

namespace PaperMalKing.MyAnimeList.UpdateProvider.Tests;

public sealed class MalHttpClientConfigurationTests
{
	[Test]
	public async Task UnofficialClientUsesConfiguredUserAgent()
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
			{
				[$"{Constants.Name}:{nameof(MalOptions.AmountOfRequests)}"] = "1",
				[$"{Constants.Name}:{nameof(MalOptions.PeriodInMilliseconds)}"] = "1000",
				[$"{Constants.Name}:{nameof(MalOptions.DelayBetweenChecksInMilliseconds)}"] = "60000",
				[$"{Constants.Name}:{nameof(MalOptions.ClientId)}"] = "test-client-id",
			})
			.Build();

		var services = new ServiceCollection();
		services.AddSingleton<IConfiguration>(configuration);
		services.AddLogging();
		services.AddMyAnimeList(configuration);

		await using var provider = services.BuildServiceProvider();
		using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(Constants.UnOfficialApiHttpClientName);

		var userAgent = client.DefaultRequestHeaders.UserAgent.ToString();
		await Assert.That(userAgent).IsEqualTo(Constants.UserAgent);
	}
}
