// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.Common;

public static class ApplicationCommandModuleRegistrationExtensions
{
	public static IServiceCollection RegisterApplicationCommandModule<
		[DynamicallyAccessedMembers(
			DynamicallyAccessedMemberTypes.PublicConstructors
			| DynamicallyAccessedMemberTypes.PublicMethods
			| DynamicallyAccessedMemberTypes.PublicNestedTypes)] TModule>(
		this IServiceCollection services)
		where TModule : ApplicationCommandModule<ApplicationCommandContext>
	{
		services.AddSingleton(new ApplicationCommandModuleRegistration(static service => service.AddModule<TModule>()));
		return services;
	}
}
