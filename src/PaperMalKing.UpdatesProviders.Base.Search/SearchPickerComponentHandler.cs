// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Hosting.Gateway;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal sealed partial class SearchPickerComponentHandler(
	SearchPicker _picker,
	ILogger<SearchPickerComponentHandler> _logger) : IInteractionCreateGatewayHandler
{
	public async ValueTask HandleAsync(Interaction arg)
	{
		if (arg is not MessageComponentInteraction componentInteraction)
		{
			return;
		}

		try
		{
			await _picker.HandleAsync(new DiscordPickerInteraction(componentInteraction));
		}
#pragma warning disable CA1031
		catch (Exception ex)
#pragma warning restore CA1031
		{
			LogUnhandledPickerInteractionError(_logger, ex, componentInteraction.Data.CustomId);
		}
	}

	[LoggerMessage(LogLevel.Error, "Unhandled error while handling search picker component interaction {CustomId}")]
	private static partial void LogUnhandledPickerInteractionError(ILogger logger, Exception ex, string customId);
}
