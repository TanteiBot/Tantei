// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord;
using NetCord.JsonModels;
using PaperMalKing.Startup.Web;

namespace Tantei.Tests;

public sealed class ApplicationOwnerServiceTests
{
	private const ulong ApplicationId = 100UL;
	private const ulong TeamId = 10UL;
	private const ulong SoloOwnerId = 42UL;
	private const ulong NonOwnerId = 99UL;
	private const ulong TeamOwnerId = 1UL;
	private const ulong AcceptedAdminId = 2UL;
	private const ulong AcceptedDeveloperId = 3UL;
	private const ulong AcceptedReadOnlyId = 4UL;
	private const ulong InvitedAdminId = 5UL;
	private const ulong RetriedOwnerId = 77UL;
	private const int MaxAttempts = 3;
	private const int RetryCount = 2;

	[Test]
	public async Task IsOwnerReturnsFalseWhileUnpopulated()
	{
		var logger = new RecordingLogger<ApplicationOwnerService>();
		var service = new ApplicationOwnerService(_ => Task.FromResult(CreateSoloApplication(TeamOwnerId)), logger);

		await Assert.That(service.IsOwner(TeamOwnerId)).IsFalse();
	}

	[Test]
	public async Task SoloApplicationGrantsOwnershipOnlyToOwner()
	{
		var logger = new RecordingLogger<ApplicationOwnerService>();
		var service = new ApplicationOwnerService(_ => Task.FromResult(CreateSoloApplication(SoloOwnerId)), logger);

		await service.PopulateAsync();

		await Assert.That(service.IsOwner(SoloOwnerId)).IsTrue();
		await Assert.That(service.IsOwner(NonOwnerId)).IsFalse();
	}

	[Test]
	public async Task TeamApplicationIncludesTeamOwnerAndAcceptedAdminsOnly()
	{
		var team = new JsonTeam
		{
			Id = TeamId,
			OwnerId = TeamOwnerId,
			Name = "Tantei Team",
			Users =
			[
				CreateTeamUser(TeamId, AcceptedAdminId, MembershipState.Accepted, TeamRole.Admin),
				CreateTeamUser(TeamId, AcceptedDeveloperId, MembershipState.Accepted, TeamRole.Developer),
				CreateTeamUser(TeamId, AcceptedReadOnlyId, MembershipState.Accepted, TeamRole.ReadOnly),
				CreateTeamUser(TeamId, InvitedAdminId, MembershipState.Invited, TeamRole.Admin),
			],
		};
		var application = new CurrentApplication(new JsonApplication { Id = ApplicationId, Name = "Tantei", Team = team }, null!);
		var logger = new RecordingLogger<ApplicationOwnerService>();
		var service = new ApplicationOwnerService(_ => Task.FromResult(application), logger);

		await service.PopulateAsync();

		await Assert.That(service.IsOwner(TeamOwnerId)).IsTrue();
		await Assert.That(service.IsOwner(AcceptedAdminId)).IsTrue();
		await Assert.That(service.IsOwner(AcceptedDeveloperId)).IsFalse();
		await Assert.That(service.IsOwner(AcceptedReadOnlyId)).IsFalse();
		await Assert.That(service.IsOwner(InvitedAdminId)).IsFalse();
	}

	[Test]
	public async Task PopulateRetriesTransientFailureAndPopulatesOnSuccess()
	{
		var timeProvider = new FakeTimeProvider();
		var logger = new RecordingLogger<ApplicationOwnerService>();
		var attempts = 0;

		var service = new ApplicationOwnerService(
			_ =>
			{
				attempts++;
				if (attempts < MaxAttempts)
				{
					throw new HttpRequestException("transient");
				}

				return Task.FromResult(CreateSoloApplication(RetriedOwnerId));
			},
			logger,
			timeProvider);

		var populateTask = service.PopulateAsync(maxAttempts: MaxAttempts, retryDelay: TimeSpan.FromSeconds(5));

		for (var i = 0; i < RetryCount; i++)
		{
			timeProvider.Advance(TimeSpan.FromSeconds(5));
			await Task.Yield();
		}

		await populateTask;

		await Assert.That(attempts).IsEqualTo(MaxAttempts);
		await Assert.That(service.IsOwner(RetriedOwnerId)).IsTrue();
	}

	private static CurrentApplication CreateSoloApplication(ulong ownerId)
	{
		return new CurrentApplication(
			new JsonApplication
			{
				Id = ApplicationId,
				Name = "Tantei",
				Owner = new JsonUser { Id = ownerId, Username = "owner" },
			},
			null!);
	}

	private static JsonTeamUser CreateTeamUser(ulong teamId, ulong userId, MembershipState membershipState, TeamRole role)
	{
		return new JsonTeamUser
		{
			TeamId = teamId,
			MembershipState = membershipState,
			Role = role,
			User = new JsonUser { Id = userId, Username = $"user-{userId}" },
		};
	}
}
