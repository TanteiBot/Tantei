// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using PaperMalKing.Common;
using PaperMalKing.Database.Models;
using PaperMalKing.UpdatesProviders.Base.Exceptions;

namespace PaperMalKing.UpdatesProviders.Base.Colors;

public abstract class BaseColorsCommandsModule<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TUser,
											   [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] TUpdateType>(
	ILogger<BaseColorsCommandsModule<TUser, TUpdateType>> logger,
	CustomColorService<TUser, TUpdateType> colorService,
	InteractionResponseState responseState) : BotCommandsModule(responseState)
	where TUser : class, IUpdateProviderUser
	where TUpdateType : unmanaged, Enum
{
	protected override bool IsResponseVisibleOnlyForRequester => true;

	public virtual async Task SetColor(string unparsedUpdateType, string colorValue)
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);
		try
		{
			if (!DiscordColorHelpers.TryParseHex(colorValue, out var color))
			{
				throw new UserProcessingException($"Invalid hex color '{colorValue}'. Expected format is [#]RRGGBB.");
			}

			var updateType = UpdateTypesHelper<TUpdateType>.Parse(unparsedUpdateType);
			await colorService.SetColorAsync(this.Context.User.Id, updateType, color);
			await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully set color of {updateType}"));
		}
		catch (Exception ex)
		{
			logger.FailedToSetColor(ex, unparsedUpdateType, colorValue);
			throw;
		}
	}

	public virtual async Task RemoveColor(string unparsedUpdateType)
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);
		try
		{
			var updateType = UpdateTypesHelper<TUpdateType>.Parse(unparsedUpdateType);
			await colorService.RemoveColorAsync(this.Context.User.Id, updateType);
			await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully removed color of {updateType}"));
		}
		catch (Exception ex)
		{
			logger.FailedToRemoveColor(ex, unparsedUpdateType);
			throw;
		}
	}

	public virtual async Task ListOverridenColor()
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);
		var colors = colorService.OverridenColors(this.Context.User.Id);
		await this.EditResponseAsync(EmbedTemplate
										 .SuccessEmbed(string.IsNullOrWhiteSpace(colors) ? "You have no colors overriden" : "Your overriden colors")
										 .WithDescription(colors));
	}
}
