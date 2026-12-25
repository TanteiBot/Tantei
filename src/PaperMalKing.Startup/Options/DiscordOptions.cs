// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetCord;
using NetCord.Gateway;

namespace PaperMalKing.Startup.Options;

public sealed class DiscordOptions
{
	public const string Discord = "Discord";

	[Required]
	[StringLength(int.MaxValue, MinimumLength = 1)]
	public string Token { get; init; } = null!;

	[Required]
	[StringLength(int.MaxValue, MinimumLength = 1)]
	public string ClientId { get; init; } = null!;

	[Required]
	[StringLength(int.MaxValue, MinimumLength = 1)]
	public string ClientSecret { get; init; } = null!;

	[Required]
	[Length(1, int.MaxValue)]
	[ValidateEnumeratedItems]
	public IReadOnlyList<DiscordActivityOptions> Activities { get; init; } = [];

	public sealed class DiscordActivityOptions
	{
		[Required]
		[StringLength(int.MaxValue, MinimumLength = 1)]
		public string ActivityType { get; init; } = null!;

		[Required]
		[StringLength(int.MaxValue, MinimumLength = 1)]
		public string PresenceText { get; init; } = null!;

		[Required]
		[Range(1, int.MaxValue)]
		public int TimeToBeDisplayedInMilliseconds { get; init; }

		[Required]
		[StringLength(int.MaxValue, MinimumLength = 1)]
		public string Status { get; init; } = null!;

		public static UserActivityType ParseActivityType(string value, ILogger logger)
		{
			if (string.Equals(value, "ListeningTo", StringComparison.OrdinalIgnoreCase))
			{
				return UserActivityType.Listening;
			}

			if (Enum.TryParse<UserActivityType>(value, ignoreCase: true, out var activityType))
			{
				return activityType;
			}

			var correctActivities = string.Join(", ", Enum.GetValues<UserActivityType>());
			logger.CouldNotParseCorrectActivityWarning(value, correctActivities);
			return UserActivityType.Playing;
		}

		public static UserStatusType ParseStatusType(string value, ILogger logger)
		{
			if (Enum.TryParse<UserStatusType>(value, ignoreCase: true, out var status))
			{
				return status;
			}

			var correctStatuses = string.Join(", ", Enum.GetValues<UserStatusType>());
			logger.CouldNotParseCorrectStatusWarning(value, correctStatuses);
			return UserStatusType.Online;
		}

		public (UserActivityType ActivityType, UserStatusType Status) ParsePresence(ILogger logger)
		{
			var activityType = ParseActivityType(this.ActivityType, logger);
			var status = ParseStatusType(this.Status, logger);
			return (activityType, status);
		}
	}
}