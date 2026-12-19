// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetCord.Gateway;
using PaperMalKing.Startup.Options;
using PaperMalKing.Startup.Web;

namespace PaperMalKing.Startup.Services.Background;

internal sealed class DiscordPresenceService(
	GatewayClient gatewayClient,
	GatewayLifecycleHandler lifecycleHandler,
	ApplicationOwnerService applicationOwnerService,
	IOptions<DiscordOptions> options,
	ILogger<DiscordPresenceService> logger) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await applicationOwnerService.PopulateAsync(cancellationToken: stoppingToken);

		var activities = options.Value.Activities;
		if (activities.Count <= 1)
		{
			logger.NoStatusWouldBeChanged();
			return;
		}

		await lifecycleHandler.WaitForInitialReadyAsync(stoppingToken);

		var parsedActivities = activities.Select(a =>
		{
			var (activityType, status) = a.ParsePresence(logger);
			return (Activity: new UserActivityProperties(a.PresenceText, activityType), Status: status, Delay: TimeSpan.FromMilliseconds(a.TimeToBeDisplayedInMilliseconds));
		}).ToArray();

		var index = 0;
		while (!stoppingToken.IsCancellationRequested)
		{
			var (_, _, delay) = parsedActivities[index];
			await Task.Delay(delay, stoppingToken);
			index = (index + 1) % parsedActivities.Length;
			var (activity, status, _) = parsedActivities[index];
			try
			{
				await gatewayClient.UpdatePresenceAsync(new PresenceProperties(status)
				{
					Activities = [activity],
				}, cancellationToken: stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
#pragma warning disable CA1031
			catch (Exception ex)
#pragma warning restore CA1031
			{
				logger.ErrorOccuredWhileChangingDiscordPresence(ex);
			}
		}
	}
}
