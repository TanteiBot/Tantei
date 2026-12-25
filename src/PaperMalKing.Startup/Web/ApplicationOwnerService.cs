// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Collections.Frozen;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using PaperMalKing.Common;

namespace PaperMalKing.Startup.Web;

public sealed class ApplicationOwnerService(
	Func<CancellationToken, Task<CurrentApplication>> fetchApplication,
	ILogger<ApplicationOwnerService> logger,
	TimeProvider? timeProvider = null) : IApplicationOwners
{
	public const int DefaultMaxAttempts = 3;
	public static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(5);

	private readonly Func<CancellationToken, Task<CurrentApplication>> _fetchApplication = fetchApplication;
	private readonly ILogger<ApplicationOwnerService> _logger = logger;
	private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
	private FrozenSet<ulong> _ownerIds = [];

	public IReadOnlyCollection<ulong> OwnerIds => Volatile.Read(ref this._ownerIds);

	[ActivatorUtilitiesConstructor]
	public ApplicationOwnerService(GatewayClient gatewayClient, ILogger<ApplicationOwnerService> logger, TimeProvider? timeProvider = null)
		: this(ct => gatewayClient.Rest.GetCurrentApplicationAsync(cancellationToken: ct), logger, timeProvider)
	{
	}

	public static FrozenSet<ulong> ExtractOwnerIds(Application application)
	{
		if (application.Team is { } team)
		{
			var owners = new HashSet<ulong> { team.OwnerId };
			foreach (var member in team.Users.Where(static m => m.MembershipState is MembershipState.Accepted && m.Role is TeamRole.Admin))
			{
				owners.Add(member.Id);
			}

			return owners.ToFrozenSet();
		}

		return application.Owner is { } owner
			? FrozenSet.Create(owner.Id)
			: [];
	}

	public bool IsOwner(ulong discordUserId)
	{
		return Volatile.Read(ref this._ownerIds).Contains(discordUserId);
	}

	public async Task PopulateAsync(
		int maxAttempts = DefaultMaxAttempts,
		TimeSpan? retryDelay = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);

		var delay = retryDelay ?? DefaultRetryDelay;

		for (var attempt = 1; attempt <= maxAttempts; attempt++)
		{
			try
			{
				var application = await this._fetchApplication(cancellationToken);
				var ownerIds = ExtractOwnerIds(application);
				Volatile.Write(ref this._ownerIds, ownerIds);
				this._logger.LoadedApplicationOwners(ownerIds.Count);
				return;
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex) when (attempt < maxAttempts)
			{
				this._logger.FailedToFetchApplicationOwnersRetrying(ex, attempt, maxAttempts);
				await Task.Delay(delay, this._timeProvider, cancellationToken);
			}
#pragma warning disable CA1031
			catch (Exception ex)
#pragma warning restore CA1031
			{
				this._logger.FailedToFetchApplicationOwners(ex, maxAttempts);
				return;
			}
		}
	}
}
