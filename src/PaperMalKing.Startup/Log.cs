// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Rest;
using PaperMalKing.Startup.Data;
using PaperMalKing.Startup.Services;
using PaperMalKing.Startup.Services.Background;
using PaperMalKing.Startup.Web;
using PaperMalKing.Startup.Web.Guilds;
using PaperMalKing.Startup.Web.Tokens;

namespace PaperMalKing.Startup;

internal static partial class Log
{
	[LoggerMessage(LogLevel.Trace, "Building {@UpdateProvidersConfigurationService}")]
	public static partial void BuildingUpdateProvidersConfigurationService(this ILogger<UpdateProvidersConfigurationService> logger,
																		   Type updateProvidersConfigurationService);

	[LoggerMessage(LogLevel.Trace, "Built {@updateProvidersConfigurationService}")]
	public static partial void BuiltUpdateProvidersConfigurationService(this ILogger<UpdateProvidersConfigurationService> logger,
																		Type updateProvidersConfigurationService);

	[LoggerMessage(LogLevel.Debug, "Registering {UpdateProvider} update provider")]
	public static partial void RegisteringUpdateProvider(this ILogger<UpdateProvidersConfigurationService> logger, string updateProvider);

	[LoggerMessage(LogLevel.Critical, "No update providers were registered")]
	public static partial void NoUpdateProvidersRegistered(this ILogger<UpdateProvidersConfigurationService> logger);

	[LoggerMessage(LogLevel.Information, "Starting to look for users without links to any guild, or users that left server while bot was offline")]
	public static partial void StartingUserCleanup(this ILogger<UserCleanupService> logger);

	[LoggerMessage(LogLevel.Information, "Finishing looking for users without links to any guild")]
	public static partial void FinishingUserCleanup(this ILogger<UserCleanupService> logger);

	[LoggerMessage(LogLevel.Warning, "Posting update to {Channel} - {@Embed}")]
#pragma warning disable EXTEXP0003
	public static partial void PostingUpdate(this ILogger<UpdatePoster> logger, TextChannel channel, [LogProperties(Transitive = true)] EmbedProperties embed);
#pragma warning restore EXTEXP0003

	[LoggerMessage(LogLevel.Debug, "{Command} was successfully executed by request of {Member}")]
	public static partial void CommandSuccessfullyExecuted(this ILogger logger, string command, User member);

	[LoggerMessage(LogLevel.Error, "{Command} errored with exception while trying to be executed by {Member}")]
	public static partial void CommandErrored(this ILogger logger, Exception ex, string command, User member);

	[LoggerMessage(LogLevel.Warning, "{Command} errored with exception that may be part of normal flow while trying to be executed by {Member}")]
	public static partial void UserFacingCommandErrored(this ILogger logger, Exception ex, string command, User member);

	[LoggerMessage(LogLevel.Warning, "{Command} failed for {Member}: {Message}")]
	public static partial void CommandFailed(this ILogger logger, string command, User member, string message);

	[LoggerMessage(LogLevel.Information, "Updating channel of {Guild} from {CurrentChannelId} to {NewChannelId}")]
	public static partial void UpdatingChannel(this ILogger<GuildManagementService> logger, Guild guild, ulong currentChannelId,
											   ulong newChannelId);

	[LoggerMessage(LogLevel.Information, "Setting channel for guild {Guild} at {ChannelId}")]
	public static partial void SettingChannelForGuild(this ILogger<GuildManagementService> logger, Guild guild, ulong channelId);

	[LoggerMessage(LogLevel.Information, "Removing guild with {Id}")]
	public static partial void RemovingGuild(this ILogger<GuildManagementService> logger, ulong id);

	[LoggerMessage(LogLevel.Information, "Guild {GuildId} became unavailable")]
	public static partial void GuildBecameUnavailable(this ILogger<GuildDeleteHandler> logger, ulong guildId);

	[LoggerMessage(LogLevel.Information, "Bot was removed from guild {GuildId}")]
	public static partial void BotWasRemovedFromGuild(this ILogger<GuildDeleteHandler> logger, ulong guildId);

	[LoggerMessage(LogLevel.Critical, "Task on removing guild from db faulted")]
	public static partial void RemovingGuildFromDbFailed(this ILogger<GuildDeleteHandler> logger, Exception? exception);

	[LoggerMessage(LogLevel.Information, "Discord client resumed")]
	public static partial void DiscordClientResumed(this ILogger<GatewayLifecycleHandler> logger);

	[LoggerMessage(LogLevel.Information, "Discord client ready")]
	public static partial void DiscordClientReady(this ILogger<GatewayLifecycleHandler> logger);

	[LoggerMessage(LogLevel.Warning, "Discord client disconnected (CloseStatus: {CloseStatus}, Description: {CloseStatusDescription}, Reconnect: {Reconnect})")]
	public static partial void DiscordClientDisconnected(this ILogger<GatewayLifecycleHandler> logger, WebSocketCloseStatus? closeStatus, string? closeStatusDescription, bool reconnect);

	[LoggerMessage(LogLevel.Debug, "User {Member} left guild {GuildId}")]
	public static partial void UserLeftGuild(this ILogger<GuildUserRemoveHandler> logger, User member, ulong guildId);

	[LoggerMessage(LogLevel.Debug, "User {Member} that left wasn't saved in db")]
	public static partial void UserThatLeftWasNotInDb(this ILogger<GuildUserRemoveHandler> logger, User member);

	[LoggerMessage(LogLevel.Error, "Task on removing left member from the guild failed due to unknown reason")]
	public static partial void TaskOnRemovingUserFailed(this ILogger<GuildUserRemoveHandler> logger, Exception? exception);

	[LoggerMessage(LogLevel.Error, "Error occured while updating Discord presence")]
	public static partial void ErrorOccuredWhileChangingDiscordPresence(this ILogger<DiscordPresenceService> logger, Exception? exception);

	[LoggerMessage(LogLevel.Information, "Found only one Discord status in options so it won't be changed")]
	public static partial void NoStatusWouldBeChanged(this ILogger<DiscordPresenceService> logger);

	[LoggerMessage(LogLevel.Debug, "Starting querying posting channels")]
	public static partial void StartingQueryingPostingChannels(this ILogger<UpdatePublishingService> logger);

	[LoggerMessage(LogLevel.Debug, "Ended querying posting channels")]
	public static partial void EndedQueryingPostingChannels(this ILogger<UpdatePublishingService> logger);

	[LoggerMessage(LogLevel.Debug, "Trying to get guild with {Id}")]
	public static partial void TryingToGetGuildWithId(this ILogger<UpdatePublishingService> logger, ulong id);

	[LoggerMessage(LogLevel.Warning, "Guild {GuildId} was not found in gateway cache while loading posting channels")]
	public static partial void GuildNotFoundInCache(this ILogger<UpdatePublishingService> logger, ulong guildId);

	[LoggerMessage(LogLevel.Warning, "Posting channel {ChannelId} in guild {GuildId} could not be resolved")]
	public static partial void PostingChannelCouldNotBeResolved(this ILogger<UpdatePublishingService> logger, ulong guildId, ulong channelId);

	[LoggerMessage(LogLevel.Warning, "Failed to resolve posting channel {ChannelId} in guild {GuildId}")]
	public static partial void FailedToResolvePostingChannel(this ILogger<UpdatePublishingService> logger, Exception ex, ulong guildId, ulong channelId);

	[LoggerMessage(LogLevel.Trace, "Loaded guild {Guild}")]
	public static partial void LoadedGuild(this ILogger<UpdatePublishingService> logger, Guild? guild);

	[LoggerMessage(LogLevel.Trace, "Loaded channel {Channel} in guild {DiscordGuild}")]
	public static partial void LoadedChannelInGuild(this ILogger<UpdatePublishingService> logger, TextChannel? channel, Guild? discordGuild);

	[LoggerMessage(LogLevel.Error, "Task on loading channels to post to failed")]
	public static partial void LoadingChannelsToPostFailed(this ILogger logger, Exception? ex);

	[LoggerMessage(LogLevel.Warning, "Rejecting authentication cookie without a parsable Discord user id")]
	public static partial void RejectingPrincipalWithoutDiscordId(this ILogger<TanteiCookieEvents> logger);

	[LoggerMessage(LogLevel.Warning, "Failed to fetch Discord guilds for user {DiscordUserId} at sign-in")]
	public static partial void FailedToFetchDiscordGuildsAtSignIn(this ILogger<DiscordUserGuildsClient> logger, Exception ex, ulong discordUserId);

	[LoggerMessage(LogLevel.Warning, "Failed to refetch Discord guilds for user {DiscordUserId} after a cache miss")]
	public static partial void FailedToRefetchDiscordGuilds(this ILogger<UserGuildsProvider> logger, Exception ex, ulong discordUserId);

	[LoggerMessage(LogLevel.Information, "Discarding unusable Discord OAuth token for {DiscordUserId} because Discord reported {Error}")]
	public static partial void DiscardingUnusableDiscordToken(this ILogger<DiscordTokenRefreshService> logger, ulong discordUserId, string? error);

	[LoggerMessage(LogLevel.Warning, "Failed to refresh Discord OAuth token for {DiscordUserId} due to a transient error, {StatusCode}")]
	public static partial void TransientDiscordTokenRefreshFailure(this ILogger<DiscordTokenRefreshService> logger, ulong discordUserId,
																	 System.Net.HttpStatusCode statusCode);

	[LoggerMessage(LogLevel.Warning, "Failed to refresh Discord OAuth token for {DiscordUserId} because Discord could not be reached")]
	public static partial void DiscordTokenRefreshUnreachable(this ILogger<DiscordTokenRefreshService> logger, Exception ex, ulong discordUserId);

	[LoggerMessage(LogLevel.Warning, "Failed to check guild admin status for {DiscordUserId} in guild {GuildId}")]
	public static partial void FailedToCheckGuildAdminStatus(this ILogger<BotGuildPresence> logger, Exception ex, ulong guildId, ulong discordUserId);

	[LoggerMessage(LogLevel.Information, "Pruned {Count} unused Discord OAuth tokens")]
	public static partial void PrunedUnusedDiscordTokens(this ILogger<UserCleanupService> logger, int count);

	[LoggerMessage(LogLevel.Error, "Lost a freshly rotated Discord OAuth token for {DiscordUserId} because the row could not be updated or inserted")]
	public static partial void FailedToPersistRotatedDiscordToken(this ILogger<DiscordOAuthTokenStore> logger, ulong discordUserId);

	[LoggerMessage(LogLevel.Information, "Loaded {Count} Discord application owner(s)")]
	public static partial void LoadedApplicationOwners(this ILogger<ApplicationOwnerService> logger, int count);

	[LoggerMessage(LogLevel.Warning, "Failed to fetch Discord application owners (attempt {Attempt}/{MaxAttempts}), retrying")]
	public static partial void FailedToFetchApplicationOwnersRetrying(this ILogger<ApplicationOwnerService> logger, Exception ex, int attempt, int maxAttempts);

	[LoggerMessage(LogLevel.Error, "Failed to fetch Discord application owners after {MaxAttempts} attempts")]
	public static partial void FailedToFetchApplicationOwners(this ILogger<ApplicationOwnerService> logger, Exception ex, int maxAttempts);

	[LoggerMessage(LogLevel.Warning, "Couldn't parse correct UserActivityType from {ActivityType}, correct values are {CorrectActivities}")]
	public static partial void CouldNotParseCorrectActivityWarning(this ILogger logger, string activityType, string correctActivities);

	[LoggerMessage(LogLevel.Warning, "Couldn't parse correct UserStatusType from {Status}, correct values are {CorrectStatuses}")]
	public static partial void CouldNotParseCorrectStatusWarning(this ILogger logger, string status, string correctStatuses);

	[LoggerMessage(LogLevel.Information, "Discord gateway started")]
	public static partial void DiscordGatewayStarted(this ILogger<DiscordGatewayStartupService> logger);

	[LoggerMessage(LogLevel.Warning, "Failed to connect to Discord gateway, retrying in {RetryDelay}")]
	public static partial void FailedToStartDiscordGatewayRetrying(this ILogger<DiscordGatewayStartupService> logger, Exception ex, TimeSpan retryDelay);

	[LoggerMessage(LogLevel.Warning, "Failed to close Discord gateway during shutdown")]
	public static partial void FailedToCloseDiscordGateway(this ILogger<DiscordGatewayStartupService> logger, Exception ex);

	[LoggerMessage(LogLevel.Information, "Registered {Count} Discord application command(s)")]
	public static partial void RegisteredApplicationCommands(this ILogger<DiscordGatewayStartupService> logger, int count);

	[LoggerMessage(LogLevel.Warning, "Failed to register Discord application commands, retrying in {RetryDelay}")]
	public static partial void FailedToRegisterApplicationCommandsRetrying(this ILogger<DiscordGatewayStartupService> logger, Exception ex, TimeSpan retryDelay);
}
