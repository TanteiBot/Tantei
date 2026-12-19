// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;
using NetCord.Rest;

namespace PaperMalKing.Common;

public static class EmbedTemplate
{
	private static readonly Color RedColor = new(0xE74C3C);
	private static readonly Color GreenishColor = new(0x10C710);

	public static EmbedProperties UnknownErrorEmbed =>
		ErrorEmbed("Unknown error occured, try again later or contact the owner in case of sequential fails", "Unknown Error");

	public static EmbedProperties ErrorEmbed(string errorMessage, string? title = null)
	{
		return new()
		{
			Title = title ?? "Error occured",
			Description = errorMessage,
			Color = RedColor,
		};
	}

	public static EmbedProperties SuccessEmbed(string message)
	{
		const int discordTitleLengthLimit = 256;
		var embed = new EmbedProperties
		{
			Color = GreenishColor,
		};
		return message.Length > discordTitleLengthLimit ? embed.WithDescription(message) : embed.WithTitle(message);
	}
}
