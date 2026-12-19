// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace PaperMalKing.UpdatesProviders.Base.Search.Tests;

public sealed class SearchPickerRegistrationTests
{
	private const string GatewayHandlerMetadataTypeName = "NetCord.Hosting.IGatewayHandlerMetadata";

	[Test]
	public async Task AddSearchRegistersOneSingletonGatewayHandler()
	{
		var services = new ServiceCollection();
		services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
		services.AddSearch();
		await using var provider = services.BuildServiceProvider();

		var concreteDescriptor = services.Single(static d => d.ServiceType == typeof(SearchPickerComponentHandler));
		var metadataCount = services.Count(static d => string.Equals(d.ServiceType.FullName, GatewayHandlerMetadataTypeName, StringComparison.Ordinal));

		await Assert.That(concreteDescriptor.Lifetime).IsEqualTo(ServiceLifetime.Singleton);
		await Assert.That(metadataCount).IsEqualTo(1);
		await Assert.That(provider.GetRequiredService<SearchPickerComponentHandler>()).IsNotNull();
		await Assert.That(provider.GetService<SearchPicker>()).IsNotNull();
		await Assert.That(provider.GetService<SearchOrchestrator>()).IsNotNull();
	}

	[Test]
	public async Task AddSearchIsIdempotentAcrossRepeatedCalls()
	{
		var services = new ServiceCollection();
		services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));

		services.AddSearch();
		services.AddSearch();
		await using var provider = services.BuildServiceProvider();

		var concreteCount = services.Count(static d => d.ServiceType == typeof(SearchPickerComponentHandler));
		var metadataCount = services.Count(static d => string.Equals(d.ServiceType.FullName, GatewayHandlerMetadataTypeName, StringComparison.Ordinal));

		await Assert.That(concreteCount).IsEqualTo(1);
		await Assert.That(metadataCount).IsEqualTo(1);
		await Assert.That(provider.GetService<SearchPicker>()).IsNotNull();
		await Assert.That(provider.GetService<SearchOrchestrator>()).IsNotNull();
	}
}
