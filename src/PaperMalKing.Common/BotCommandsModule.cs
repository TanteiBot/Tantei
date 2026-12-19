// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.Common;

public abstract class BotCommandsModule(InteractionResponseState responseState) : ApplicationCommandModule<ApplicationCommandContext>
{
	protected abstract bool IsResponseVisibleOnlyForRequester { get; }

	protected static IDisposable? CreateLoggerScope(ILogger<BotCommandsModule> logger, ApplicationCommandContext ctx)
		=> logger.ExecutingCommandByUserScope(
			ctx.Interaction.Data.Name,
			ctx.User.Username,
			ctx.Guild?.Name ?? string.Empty);

	protected async Task DeferAsync()
	{
		var flags = this.IsResponseVisibleOnlyForRequester ? MessageFlags.Ephemeral : (MessageFlags?)null;
		await this.RespondAsync(InteractionCallback.DeferredMessage(flags));
		responseState.MarkDeferred();
	}

	protected Task<RestMessage> EditResponseAsync(EmbedProperties embed)
	{
		return this.ModifyResponseAsync(options => options.Embeds = [embed]);
	}
}
