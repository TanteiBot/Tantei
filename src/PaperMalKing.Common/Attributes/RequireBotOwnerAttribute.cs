// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.DependencyInjection;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.Common.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class RequireBotOwnerAttribute : PreconditionAttribute<ApplicationCommandContext>
{
	public override ValueTask<PreconditionResult> EnsureCanExecuteAsync(ApplicationCommandContext context, IServiceProvider? serviceProvider)
	{
		var applicationOwners = serviceProvider?.GetService<IApplicationOwners>();
		return applicationOwners?.IsOwner(context.User.Id) == true
			? new(PreconditionResult.Success)
			: new(PreconditionResult.Fail("Only the bot owner can execute this command."));
	}
}
