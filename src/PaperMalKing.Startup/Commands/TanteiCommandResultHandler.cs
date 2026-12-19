// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Rest;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Common.Exceptions;

namespace PaperMalKing.Startup.Commands;

public sealed class TanteiCommandResultHandler : IApplicationCommandResultHandler<ApplicationCommandContext>
{
	public async ValueTask HandleResultAsync(
		IExecutionResult result,
		ApplicationCommandContext context,
		GatewayClient? client,
		ILogger logger,
		IServiceProvider services)
	{
		var commandName = context.Interaction.Data.Name;
		var user = context.User;

		if (result is not IFailResult failResult)
		{
			logger.CommandSuccessfullyExecuted(commandName, user);
			return;
		}

		EmbedProperties embed;
		if (failResult is IExceptionResult exceptionResult)
		{
			if (exceptionResult.Exception is UserFacingException userFacingException)
			{
				logger.UserFacingCommandErrored(userFacingException, commandName, user);
				embed = EmbedTemplate.ErrorEmbed(userFacingException.FullMessage, userFacingException.Title);
			}
			else
			{
				logger.CommandErrored(exceptionResult.Exception, commandName, user);
				embed = EmbedTemplate.UnknownErrorEmbed;
			}
		}
		else
		{
			logger.CommandFailed(commandName, user, failResult.Message);
			embed = EmbedTemplate.ErrorEmbed(failResult.Message);
		}

		var responseState = services.GetService<InteractionResponseState>();
		if (responseState?.IsDeferred == true)
		{
			await context.Interaction.ModifyResponseAsync(options => options.Embeds = [embed]);
		}
		else
		{
			await context.Interaction.SendResponseAsync(InteractionCallback.Message(new InteractionMessageProperties
			{
				Embeds = [embed],
				Flags = MessageFlags.Ephemeral,
			}));
		}
	}
}
