// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using NetCord;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.Common.Attributes;

/// <summary>
/// Defines that command or group of commands can only be executed by owner of the bot or user with specified permissions.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class OwnerOrPermissionsAttribute : PreconditionAttribute<ApplicationCommandContext>
{
	/// <summary>
	/// Gets permissions needed to execute command.
	/// </summary>
	public Permissions Permissions { get; }

	/// <summary>
	/// Initializes a new instance of the <see cref="OwnerOrPermissionsAttribute"/> class.
	/// Defines that command or group of commands can only be executed by owner of the bot or user with specified permissions.
	/// </summary>
	/// <param name="permissions">Permissions needed to execute command.</param>
	[SuppressMessage("Style", "IDE0290:Use primary constructor", Justification = "Not worth it on attribute")]
	public OwnerOrPermissionsAttribute(Permissions permissions)
	{
		this.Permissions = permissions;
	}

	public override ValueTask<PreconditionResult> EnsureCanExecuteAsync(ApplicationCommandContext context, IServiceProvider? serviceProvider)
	{
		var applicationOwners = serviceProvider?.GetService<IApplicationOwners>();
		if (applicationOwners?.IsOwner(context.User.Id) == true)
		{
			return new(PreconditionResult.Success);
		}

		if (context.User is not GuildUser guildUser || context.Guild is null)
		{
			return new(PreconditionResult.Fail("This command can only be executed by the bot owner or a user with the required guild permissions."));
		}

		var permissions = guildUser.GetPermissions(context.Guild);
		return (permissions & this.Permissions) == this.Permissions
			? new(PreconditionResult.Success)
			: new(PreconditionResult.Fail($"You need the {this.Permissions} permission to execute this command."));
	}
}
