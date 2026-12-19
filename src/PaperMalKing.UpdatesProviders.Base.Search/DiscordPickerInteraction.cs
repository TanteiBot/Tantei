// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;
using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search;

internal sealed class DiscordPickerInteraction(MessageComponentInteraction interaction) : IPickerInteraction
{
	private bool _hasAcknowledged;

	public string CustomId => interaction.Data.CustomId;

	public IReadOnlyList<string> Values => (interaction as StringMenuInteraction)?.Data.SelectedValues ?? [];

	public ulong DiscordUserId => interaction.User.Id;

	public string DiscordDisplayName => (interaction.User as GuildUser)?.Nickname ?? interaction.User.GlobalName ?? interaction.User.Username;

	public ulong? GuildId => interaction.GuildId;

	public ulong? ChannelId => interaction.Channel.Id;

	public Task ApplyOutcomeAsync(PickerInteractionOutcome outcome, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(outcome);
		return this.ApplyOutcomeCoreAsync(outcome, cancellationToken);
	}

	private async Task ApplyOutcomeCoreAsync(PickerInteractionOutcome outcome, CancellationToken cancellationToken)
	{
		if (outcome.Replacement is null)
		{
			if (!this._hasAcknowledged)
			{
				await interaction.SendResponseAsync(InteractionCallback.DeferredModifyMessage, cancellationToken: cancellationToken).ConfigureAwait(false);
				this._hasAcknowledged = true;
			}

			return;
		}

		if (!this._hasAcknowledged)
		{
			await interaction.SendResponseAsync(
				InteractionCallback.ModifyMessage(outcome.Replacement.ApplyTo),
				cancellationToken: cancellationToken).ConfigureAwait(false);
			this._hasAcknowledged = true;
			return;
		}

		await interaction.ModifyResponseAsync(outcome.Replacement.ApplyTo, cancellationToken: cancellationToken).ConfigureAwait(false);
	}
}
