// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NetCord.Hosting.Gateway;

namespace PaperMalKing.UpdatesProviders.Base.Search.Tests;

public sealed class SearchPickerRegistrationTests
{
	[Test]
	public async Task AddSearchRegistersOneSingletonGatewayHandler()
	{
		var services = new ServiceCollection();
		services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
		services.AddSearch();
		await using var provider = services.BuildServiceProvider();

		var gatewayHandler = provider.GetServices<IInteractionCreateGatewayHandler>().OfType<SearchPickerComponentHandler>().Single();
		var concreteHandler = provider.GetRequiredService<SearchPickerComponentHandler>();

		await Assert.That(gatewayHandler).IsSameReferenceAs(concreteHandler);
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

		await Assert.That(provider.GetServices<IInteractionCreateGatewayHandler>().OfType<SearchPickerComponentHandler>().Count()).IsEqualTo(1);
	}
}
