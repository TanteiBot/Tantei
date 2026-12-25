// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;
using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal sealed class DiscordPickerMessageTarget(
	Interaction _originalInteraction,
	TextChannel _channel) : IPickerMessageTarget
{
	public async Task SendPublicAsync(EmbedProperties embed, CancellationToken cancellationToken = default)
	{
		_ = await _channel.SendMessageAsync(new MessageProperties { Embeds = [embed] }, cancellationToken: cancellationToken).ConfigureAwait(false);
	}

	public Task DeleteOriginalAsync(CancellationToken cancellationToken = default) =>
		_originalInteraction.DeleteResponseAsync(cancellationToken: cancellationToken);

	public Task EditOriginalAsync(PickerView view, CancellationToken cancellationToken = default) =>
		_originalInteraction.ModifyResponseAsync(view.ApplyTo, cancellationToken: cancellationToken);
}
