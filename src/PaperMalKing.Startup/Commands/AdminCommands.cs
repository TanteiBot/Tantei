// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using Microsoft.Extensions.Hosting;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Common.Attributes;
using PaperMalKing.Startup.Services;

namespace PaperMalKing.Startup.Commands;

[SlashCommand("admin", "Commands for owner", DefaultGuildPermissions = 0)]
[RequireBotOwner]
internal sealed class AdminCommands(
	IHostApplicationLifetime _lifetime,
	UpdateProvidersConfigurationService _providersConfigurationService,
	UserCleanupService _cleanupService,
	GuildManagementService _guildManagementService,
	InteractionResponseState _responseState) : ApplicationCommandModule<ApplicationCommandContext>
{
	[SubSlashCommand("check", "Forcefully starts checking for updates in provider")]
	public async Task ForceCheckCommand([SlashCommandParameter(Name = "name", Description = "Update provider name")] string name)
	{
		name = name.Trim();
		await this.RespondAsync(InteractionCallback.DeferredMessage(), cancellationToken: _lifetime.ApplicationStopping);
		_responseState.MarkDeferred();

		if (!_providersConfigurationService.Providers.TryGetValue(name, out var baseUpdateProvider))
		{
			baseUpdateProvider = _providersConfigurationService.Providers.Values.FirstOrDefault(p => string.Equals(p.Name.Where(char.IsUpper).ToString(), name, StringComparison.Ordinal));
		}

		var embed = baseUpdateProvider is not null
			? EmbedTemplate.SuccessEmbed("Success")
			: EmbedTemplate.ErrorEmbed("Haven't found such update provider");

		baseUpdateProvider?.StartOrRestartAfter(TimeSpan.Zero);
		await this.ModifyResponseAsync(options => options.Embeds = [embed], cancellationToken: _lifetime.ApplicationStopping);
	}

	[SubSlashCommand("restart", "Exits bot")]
	public async Task StopBotCommand()
	{
		await this.RespondAsync(InteractionCallback.Message("Exiting"), cancellationToken: _lifetime.ApplicationStopping);
		_lifetime.StopApplication();
	}

	[SubSlashCommand("cleanup", "Remove users not linked to any guilds")]
	public async Task CleanupCommand()
	{
		await this.RespondAsync(InteractionCallback.DeferredMessage(), cancellationToken: _lifetime.ApplicationStopping);
		_responseState.MarkDeferred();
		await _cleanupService.ExecuteCleanupAsync();
		await this.ModifyResponseAsync(options => options.Embeds = [EmbedTemplate.SuccessEmbed("Cleanup complete")], cancellationToken: _lifetime.ApplicationStopping);
	}

	[SubSlashCommand("force-to-leave", "Forces bot to leave from guild")]
	public async Task ForceToLeave([SlashCommandParameter(Name = "guild-id", Description = "Id of guild to leave from")] string guildId)
	{
		await this.RespondAsync(InteractionCallback.DeferredMessage(), cancellationToken: _lifetime.ApplicationStopping);
		_responseState.MarkDeferred();
		if (!ulong.TryParse(guildId, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedGuildId))
		{
			await this.ModifyResponseAsync(options => options.Embeds = [EmbedTemplate.ErrorEmbed($"'{guildId}' is not a valid guild ID.")], cancellationToken: _lifetime.ApplicationStopping);
			return;
		}

		await _guildManagementService.RemoveGuildAsync(parsedGuildId);
		await this.ModifyResponseAsync(
			options => options.Embeds = [EmbedTemplate.SuccessEmbed($"Left guild {parsedGuildId.ToString(CultureInfo.InvariantCulture)}")],
			cancellationToken: _lifetime.ApplicationStopping);
	}
}
