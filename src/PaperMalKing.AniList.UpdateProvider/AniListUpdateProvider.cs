// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using DSharpPlus.Entities;
using GraphQL.Client.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.Threading;
using PaperMalKing.AniList.UpdateProvider.CombinedResponses;
using PaperMalKing.AniList.Wrapper.Abstractions;
using PaperMalKing.AniList.Wrapper.Abstractions.Models;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.Common;
using PaperMalKing.Database;
using PaperMalKing.Database.Models.AniList;
using PaperMalKing.UpdatesProviders.Base;
using PaperMalKing.UpdatesProviders.Base.UpdateProvider;
using FavouriteType = PaperMalKing.Database.Models.AniList.FavouriteType;

namespace PaperMalKing.AniList.UpdateProvider;

internal sealed class AniListUpdateProvider(ILogger<AniListUpdateProvider> logger, IOptionsMonitor<AniListOptions> _options,
											IAniListClient _client, IDbContextFactory<DatabaseContext> _dbContextFactory)
	: BaseUpdateProvider(logger)
{
	protected override TimeSpan DelayBetweenTimerFires => TimeSpan.FromMilliseconds(_options.CurrentValue.DelayBetweenChecksInMilliseconds);

	public override string Name => ProviderConstants.Name;

	public override event AsyncEventHandler<UpdateFoundEventArgs>? UpdateFoundEvent;

	[SuppressMessage("Roslynator", "RCS1261:Resource can be disposed asynchronously", Justification = "Sqlite does not support async")]
	[SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Used for logging only")]
	protected override async Task CheckForUpdatesAsync(CancellationToken cancellationToken)
	{
		if (this.UpdateFoundEvent is null)
		{
			return;
		}

		IReadOnlyList<uint> userIds;
		using (var idsDb = _dbContextFactory.CreateDbContext())
		{
			userIds = idsDb.GetAniListUserIdsForChecking();
		}

		foreach (var userId in userIds)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}

			using var db = _dbContextFactory.CreateDbContext();
			var dbUser = db.GetAniListUserForChecking(userId);
			if (dbUser is null)
			{
				continue;
			}

			using var scope = logger.CheckingForUsersUpdatesScope(dbUser.Id);
			try
			{
				if (!await this.CheckForUserUpdatesAsync(dbUser, db, cancellationToken))
				{
					return;
				}
			}
			catch (Exception ex) when ((ex is GraphQLHttpRequestException gqhre && gqhre.StatusCode.IsServerSideError()) || ex is HttpRequestException)
			{
				logger.ServerErrorWhileCheckingUpdatesForUser(ex, dbUser.Id);
				break;
			}
			catch (Exception ex)
			{
				logger.ErrorWhileCheckingUpdatesForUser(ex, dbUser.Id);
			}
		}
	}

	private async Task<bool> CheckForUserUpdatesAsync(AniListUser dbUser, DatabaseContext db, CancellationToken cancellationToken)
	{
		using var perUserCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		perUserCancellationTokenSource.CancelAfter(TimeSpan.FromMinutes(3));
		var perUserCancellationToken = perUserCancellationTokenSource.Token;
		this.Logger.StartingToCheckUpdatesFor(dbUser.Id);
		CombinedRecentUpdatesResponse recentUserUpdates;
		try
		{
			recentUserUpdates = await _client.GetAllRecentUserUpdatesAsync(dbUser, dbUser.Features, perUserCancellationToken);
		}
		catch (GraphQLHttpRequestException ex) when (ex.Message.Contains("NotFound", StringComparison.Ordinal))
		{
			return true;
		}
		catch (TimeoutException)
		{
			this.Logger.UpdateProviderApiTimedOut();
			return false;
		}

		var isFavouritesHashMismatch = !dbUser.FavouritesIdHash.Equals(HashHelpers.FavoritesHash(recentUserUpdates.Favourites.ToFavoriteIdType()), StringComparison.Ordinal);

		var favorites = (isFavouritesHashMismatch && dbUser.Features.HasFlag(AniListUserFeatures.Favourites)) ? await this.GetFavouritesUpdatesAsync(recentUserUpdates, dbUser, db, cancellationToken) : [];

		if ((dbUser.Features.HasFlag(AniListUserFeatures.Favourites) && isFavouritesHashMismatch) ||
			(dbUser.Features.HasFlag(AniListUserFeatures.Reviews) && recentUserUpdates.Reviews.Exists(r => r.CreatedAtTimeStamp > dbUser.LastReviewTimestamp)) ||
			(dbUser.Features.HasFlag(AniListUserFeatures.AnimeList) && recentUserUpdates.Activities.Exists(a => a.Media.Type == ListType.Anime && a.CreatedAtTimestamp > dbUser.LastActivityTimestamp)) ||
			(dbUser.Features.HasFlag(AniListUserFeatures.MangaList) && recentUserUpdates.Activities.Exists(a => a.Media.Type == ListType.Manga && a.CreatedAtTimestamp > dbUser.LastActivityTimestamp)))
		{
			db.Entry(dbUser).Reference(u => u.DiscordUser).Load();
			db.Entry(dbUser.DiscordUser).Collection(du => du.Guilds).Load();
			await this.UpdateFoundEvent.InvokeAsync(this, new(new BaseUpdate(this.GetUpdatesAsync(recentUserUpdates, favorites, dbUser, db, perUserCancellationToken)), dbUser.DiscordUser));
		}
		else
		{
			this.Logger.NoUpdatesFound(recentUserUpdates.User.Name);
			db.Entry(dbUser).State = EntityState.Unchanged;
		}

		return true;
	}

	private async Task<IReadOnlyList<DiscordEmbedBuilder>> GetFavouritesUpdatesAsync(CombinedRecentUpdatesResponse response, AniListUser user, DatabaseContext db, CancellationToken cancellationToken)
	{
		static Func<IdentifiableFavourite, AniListFavourite> FavouritesSelector(AniListUser aniListUser)
		{
			return av => new()
			{
				User = aniListUser,
				UserId = aniListUser.Id,
				Id = av.Id,
				FavouriteType = (FavouriteType)av.Type,
			};
		}

		static uint[] GetIds(IReadOnlyList<IdentifiableFavourite> collection, Func<IdentifiableFavourite, bool> predicate)
		{
			return collection.Any(predicate) ? [.. collection.Where(predicate).Select(f => f.Id),] : [];
		}

		static uint IdOf(ResolvedFavourite favourite) => favourite switch
		{
			Media media => media.Id,
			Character character => character.Id,
			Staff staff => staff.Id,
			Studio studio => studio.Id,
		};

		static void GetFavouritesEmbed(List<DiscordEmbedBuilder> aggregator,
									   IReadOnlyList<IdentifiableFavourite> addedValues,
									   IReadOnlyList<IdentifiableFavourite> removedValues,
									   ReadOnlySpan<ResolvedFavourite> obtainedValues,
									   Wrapper.Abstractions.Models.Enums.FavouriteType type,
									   User user,
									   AniListUser dbUser)
		{
			foreach (var value in obtainedValues)
			{
				var id = IdOf(value);
				bool? added = addedValues switch
				{
					_ when addedValues.Any(f => f.Id == id && f.Type == type) => true,
					_ when removedValues.Any(f => f.Id == id && f.Type == type) => false,
					_ => null,
				};

				if (added.HasValue)
				{
					aggregator.Add(FavouriteToDiscordEmbedBuilderConverter.Convert(value, user, added.Value, dbUser));
				}
			}
		}

		var convFavs = db.AniListFavourites.TagWith("Query current user favorites").TagWithCallSite().Where(x => x.UserId == user.Id).Select(f => new IdentifiableFavourite
		{
			Id = f.Id,
			Type = (Wrapper.Abstractions.Models.Enums.FavouriteType)f.FavouriteType,
		}).ToArray();

		var (addedValues, removedValues) = convFavs.GetDifference(response.Favourites);
		if (cancellationToken.IsCancellationRequested || (addedValues is [] && removedValues is []))
		{
			return [];
		}

		db.AniListFavourites.RemoveRange(removedValues.Select(FavouritesSelector(user)));
		db.AniListFavourites.AddRange(addedValues.Select(FavouritesSelector(user)));

		var changedValues = new List<IdentifiableFavourite>(addedValues.Count + removedValues.Count);
		changedValues.AddRange(addedValues);
		changedValues.AddRange(removedValues);
		var animeIds = GetIds(changedValues, f => f.Type == Wrapper.Abstractions.Models.Enums.FavouriteType.Anime);
		var mangaIds = GetIds(changedValues, f => f.Type == Wrapper.Abstractions.Models.Enums.FavouriteType.Manga);
		var charIds = GetIds(changedValues, f => f.Type == Wrapper.Abstractions.Models.Enums.FavouriteType.Characters);
		var staffIds = GetIds(changedValues, f => f.Type == Wrapper.Abstractions.Models.Enums.FavouriteType.Staff);
		var studioIds = GetIds(changedValues, f => f.Type == Wrapper.Abstractions.Models.Enums.FavouriteType.Studios);
		var hasNextPage = true;
		var combinedResponse = new CombinedFavouritesInfoResponse();
		var results = new List<DiscordEmbedBuilder>(changedValues.Count);
		for (byte page = 1; hasNextPage; page++)
		{
			var favouritesInfo = await _client.FavouritesInfoAsync(page, animeIds, mangaIds, charIds, staffIds, studioIds, (RequestOptions)user.Features, cancellationToken);
			combinedResponse.Add(favouritesInfo);
			hasNextPage = favouritesInfo.HasNextPage;
		}

		GetFavouritesEmbed(results, addedValues, removedValues, [.. combinedResponse.Anime], Wrapper.Abstractions.Models.Enums.FavouriteType.Anime, response.User, user);
		GetFavouritesEmbed(results, addedValues, removedValues, [.. combinedResponse.Manga], Wrapper.Abstractions.Models.Enums.FavouriteType.Manga, response.User, user);
		GetFavouritesEmbed(results, addedValues, removedValues, [.. combinedResponse.Characters], Wrapper.Abstractions.Models.Enums.FavouriteType.Characters, response.User, user);
		GetFavouritesEmbed(results, addedValues, removedValues, [.. combinedResponse.Staff], Wrapper.Abstractions.Models.Enums.FavouriteType.Staff, response.User, user);
		GetFavouritesEmbed(results, addedValues, removedValues, [.. combinedResponse.Studios], Wrapper.Abstractions.Models.Enums.FavouriteType.Studios, response.User, user);
		results.SortBy(x => x.Color.Value.Value);
		return results;
	}

	private async IAsyncEnumerable<UpdateContents> GetUpdatesAsync(CombinedRecentUpdatesResponse recentUserUpdates,
																		IReadOnlyList<DiscordEmbedBuilder> favorites,
																		AniListUser dbUser,
																		DatabaseContext db,
																		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		static DiscordEmbedBuilder FormatEmbed(DiscordEmbedBuilder builder, AniListUser user)
		{
			if (user.Features.HasFlag(AniListUserFeatures.Mention))
			{
				builder.AddField("By", DiscordHelpers.ToDiscordMention(user.DiscordUserId), inline: true);
			}

			if (user.Features.HasFlag(AniListUserFeatures.Website))
			{
				builder.WithAniListFooter();
			}

			return builder;
		}

		var updatesCount = 0;

		if (favorites is not [])
		{
			foreach (var deb in favorites)
			{
				yield return new() { EmbedBuilder = FormatEmbed(deb, dbUser) };

				updatesCount++;
			}

			await db.SaveChangesAndThrowOnNoneAsync(cancellationToken);

			dbUser.FavouritesIdHash = HashHelpers.FavoritesHash(db.AniListFavourites.TagWith("Query users favorites hash for updating")
																  .TagWithCallSite().Where(x => x.UserId == dbUser.Id).OrderBy(x => x.Id)
																  .ThenBy(x => x.FavouriteType)
																  .Select(x => new FavoriteIdType(x.Id, (byte)x.FavouriteType)).ToArray());
			await db.SaveChangesAndThrowOnNoneAsync(cancellationToken);
		}

		if (cancellationToken.IsCancellationRequested)
		{
			db.Entry(dbUser).State = EntityState.Unchanged;
			this.Logger.CancellationRequested();
			yield break;
		}

		if (dbUser.Features.HasFlag(AniListUserFeatures.Reviews))
		{
			recentUserUpdates.Reviews.RemoveAll(r => r.CreatedAtTimeStamp <= dbUser.LastReviewTimestamp);

			if (recentUserUpdates.Reviews is not [])
			{
				foreach (var deb in recentUserUpdates.Reviews)
				{
					yield return new() { EmbedBuilder = FormatEmbed(deb.ToDiscordEmbedBuilder(recentUserUpdates.User, dbUser), dbUser) };
					updatesCount++;
				}

				dbUser.LastReviewTimestamp = recentUserUpdates.Reviews.Max(r => r.CreatedAtTimeStamp);
				await db.SaveChangesAndThrowOnNoneAsync(cancellationToken);
			}
		}

		if (cancellationToken.IsCancellationRequested)
		{
			db.Entry(dbUser).State = EntityState.Unchanged;
			this.Logger.CancellationRequested();
			yield break;
		}

		if (dbUser.Features.HasAnyFlag(AniListUserFeatures.AnimeList, AniListUserFeatures.MangaList))
		{
			foreach (var grouping in recentUserUpdates.Activities.GroupBy(activity => activity.Media.Id).OrderBy(a => a.Max(aa => aa.CreatedAtTimestamp)))
			{
				if (cancellationToken.IsCancellationRequested)
				{
					db.Entry(dbUser).State = EntityState.Unchanged;
					this.Logger.CancellationRequested();
					yield break;
				}

				var lastListActivityOnMedia = grouping.MaxBy(activity => activity.CreatedAtTimestamp)!;
				var mediaListEntry = lastListActivityOnMedia.Media.Type == ListType.Anime
					? recentUserUpdates.AnimeList.Find(mle => mle.Id == lastListActivityOnMedia.Media.Id)
					: recentUserUpdates.MangaList.Find(mle => mle.Id == lastListActivityOnMedia.Media.Id);
				if (mediaListEntry is not null)
				{
					var embed = lastListActivityOnMedia.ToDiscordEmbedBuilder(mediaListEntry, recentUserUpdates.User, dbUser);

					yield return new() { EmbedBuilder = FormatEmbed(embed, dbUser) };

					updatesCount++;

					dbUser.LastActivityTimestamp = lastListActivityOnMedia.CreatedAtTimestamp;
					await db.SaveChangesAndThrowOnNoneAsync(cancellationToken);
				}
			}
		}

		this.Logger.FoundUpdatesForUser(updatesCount, recentUserUpdates.User.Name ?? dbUser.Id.ToString(CultureInfo.InvariantCulture));
	}
}