// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PaperMalKing.Database.Models;
using PaperMalKing.Database.Models.AniList;
using PaperMalKing.Database.Models.MyAnimeList;
using PaperMalKing.Database.Models.Shikimori;

namespace PaperMalKing.Database;

[SuppressMessage("Usage", "MA0192:Use HasFlag instead of bitwise checks", Justification = "EF Core is unlikely to support HasFlag")]
public sealed class DatabaseContext(DbContextOptions<DatabaseContext> options) : DbContext(options)
{
	public DbSet<BotUser> BotUsers => this.Set<BotUser>();

	public DbSet<DiscordGuild> DiscordGuilds => this.Set<DiscordGuild>();

	public DbSet<DiscordUser> DiscordUsers => this.Set<DiscordUser>();

	public DbSet<DiscordOAuthToken> DiscordOAuthTokens => this.Set<DiscordOAuthToken>();

	public DbSet<MalUser> MalUsers => this.Set<MalUser>();

	public DbSet<BaseMalFavorite> BaseMalFavorites => this.Set<BaseMalFavorite>();

	public DbSet<MalFavoriteAnime> MalFavoriteAnimes => this.Set<MalFavoriteAnime>();

	public DbSet<MalFavoriteManga> MalFavoriteMangas => this.Set<MalFavoriteManga>();

	public DbSet<MalFavoriteCharacter> MalFavoriteCharacters => this.Set<MalFavoriteCharacter>();

	public DbSet<MalFavoritePerson> MalFavoritePersons => this.Set<MalFavoritePerson>();

	public DbSet<MalFavoriteCompany> MalFavoriteCompanies => this.Set<MalFavoriteCompany>();

	public DbSet<ShikiUser> ShikiUsers => this.Set<ShikiUser>();

	public DbSet<ShikiFavourite> ShikiFavourites => this.Set<ShikiFavourite>();

	public DbSet<AniListUser> AniListUsers => this.Set<AniListUser>();

	public DbSet<AniListFavourite> AniListFavourites => this.Set<AniListFavourite>();

	public async Task SaveChangesAndThrowOnNoneAsync(CancellationToken cancellationToken = default)
	{
		var rows = await this.TrySaveChangesUntilDatabaseIsUnlockedAsync(cancellationToken);
		if (rows <= 0)
		{
			throw new NoChangesSavedException();
		}
	}

	private async Task<int> TrySaveChangesUntilDatabaseIsUnlockedAsync(CancellationToken cancellationToken = default)
	{
		const int sqliteBusyCode = 5; // https://www.sqlite.org/rescode.html#busy
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				return this.SaveChanges();
			}
			catch (SqliteException ex) when (ex.SqliteErrorCode == sqliteBusyCode)
			{
				// Database is locked
				await Task.Delay(TimeSpan.FromMilliseconds(500), TimeProvider.System, cancellationToken);
			}
		}

		throw new OperationCanceledException("Saving changes were cancelled");
	}

	[SuppressMessage("Roslynator", "RCS1201:Use method chaining.", Justification = "It's not preferred when creating model")]
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<MalUser>(mu =>
		{
			// Constant value because default in app can be changed anytime
			mu.HasOne(x => x.DiscordUser).WithOne().HasForeignKey<MalUser>(x => x.DiscordUserId);
			mu.Property(u => u.Features).HasSentinel(MalUserFeatures.None).HasDefaultValue(MalUserFeatures.AnimeList | MalUserFeatures.MangaList | MalUserFeatures.Favorites |
																					  MalUserFeatures.Mention | MalUserFeatures.Website | MalUserFeatures.MediaFormat |
																					  MalUserFeatures.MediaStatus); // DO NOT CHANGE. Must always be a constant, otherwise SQLite will recreate table
			mu.Property(u => u.LastUpdatedMangaListTimestamp).HasConversion<DateTimeOffsetToBinaryConverter>();
			mu.Property(u => u.LastUpdatedAnimeListTimestamp).HasConversion<DateTimeOffsetToBinaryConverter>();
			mu.Property(p => p.FavoritesIdHash).HasDefaultValue("");
			mu.HasIndex(x => x.Features);
			mu.HasIndex(x => x.DiscordUserId);
			mu.ComplexCollection(x => x.Colors, colors => colors.ToJson());
		});

		modelBuilder.Entity<DiscordGuild>(dg => dg.HasIndex(x => x.DiscordGuildId));

		modelBuilder.Entity<DiscordUser>(dg => dg.HasIndex(x => x.DiscordUserId));

		modelBuilder.Entity<DiscordOAuthToken>(dt =>
		{
			dt.Property(x => x.ExpiresAt).HasConversion<DateTimeOffsetToBinaryConverter>();
			dt.Property(x => x.LastUsedAt).HasConversion<DateTimeOffsetToBinaryConverter>();
			dt.HasIndex(x => x.LastUsedAt);
		});

		modelBuilder.Entity<BaseMalFavorite>(bmf =>
		{
			bmf.UseTphMappingStrategy();
			bmf.HasKey(k => new
			{
				k.Id,
				k.UserId,
				k.FavoriteType,
			});
			bmf.HasDiscriminator(x => x.FavoriteType)
			   .HasValue<MalFavoriteAnime>(MalFavoriteType.Anime)
			   .HasValue<MalFavoriteManga>(MalFavoriteType.Manga)
			   .HasValue<MalFavoriteCharacter>(MalFavoriteType.Character)
			   .HasValue<MalFavoritePerson>(MalFavoriteType.Person)
			   .HasValue<MalFavoriteCompany>(MalFavoriteType.Company);
			bmf.HasIndex(x => x.UserId);
			bmf.HasIndex(x => x.FavoriteType);
			bmf.HasIndex(x => x.Id);
			bmf.ToTable("MalFavorites");
		});

		modelBuilder.Entity<MalFavoriteAnime>().HasOne(x => x.User).WithMany(x => x.FavoriteAnimes).HasForeignKey(x => x.UserId);
		modelBuilder.Entity<MalFavoriteManga>().HasOne(x => x.User).WithMany(x => x.FavoriteMangas).HasForeignKey(x => x.UserId);
		modelBuilder.Entity<MalFavoriteCharacter>().HasOne(x => x.User).WithMany(x => x.FavoriteCharacters).HasForeignKey(x => x.UserId);
		modelBuilder.Entity<MalFavoritePerson>().HasOne(x => x.User).WithMany(x => x.FavoritePeople).HasForeignKey(x => x.UserId);
		modelBuilder.Entity<MalFavoriteCompany>().HasOne(x => x.User).WithMany(x => x.FavoriteCompanies).HasForeignKey(x => x.UserId);

		modelBuilder.Entity<ShikiUser>(su =>
		{
			su.HasOne(x => x.DiscordUser).WithOne().HasForeignKey<ShikiUser>(x => x.DiscordUserId);
			su.HasKey(k => k.Id);
			su.Property(u => u.Features).HasSentinel(ShikiUserFeatures.None).HasDefaultValue(ShikiUserFeatures.AnimeList | ShikiUserFeatures.MangaList | ShikiUserFeatures.Favourites |
														 ShikiUserFeatures.Mention | ShikiUserFeatures.Website | ShikiUserFeatures.MediaFormat |
														 ShikiUserFeatures.MediaStatus); // DO NOT CHANGE. Must always be a constant, otherwise SQLite will recreate table
			su.Property(x => x.FavouritesIdHash).HasDefaultValue("");
			su.HasIndex(x => x.Features);
			su.HasIndex(x => x.DiscordUserId);
			su.ComplexCollection(x => x.Achievements, achs => achs.ToJson());
			su.ComplexCollection(x => x.Colors, colors => colors.ToJson());
		});
		modelBuilder.Entity<ShikiFavourite>(sf =>
		{
			sf.HasKey(k => new
			{
				k.Id,
				k.FavType,
				k.UserId,
			});
			sf.HasIndex(p => p.UserId);
			sf.HasIndex(p => p.Id);
		});

		modelBuilder.Entity<AniListUser>(au =>
		{
			au.HasOne(x => x.DiscordUser).WithOne().HasForeignKey<AniListUser>(x => x.DiscordUserId);
			au.HasKey(k => k.Id);
			au.Property(u => u.Features).HasSentinel(AniListUserFeatures.None).HasDefaultValue(AniListUserFeatures.AnimeList | AniListUserFeatures.MangaList |
																							   AniListUserFeatures.Favourites | AniListUserFeatures.Mention | AniListUserFeatures.Website |
																							   AniListUserFeatures.MediaFormat | AniListUserFeatures.MediaStatus); // DO NOT CHANGE. Must always be a constant, otherwise SQLite will recreate table
			au.Property(x => x.FavouritesIdHash).HasDefaultValue("");
			au.HasIndex(x => x.Features);
			au.HasIndex(x => x.DiscordUserId);
			au.ComplexCollection(x => x.Colors, colors => colors.ToJson());
		});

		modelBuilder.Entity<AniListFavourite>(af =>
		{
			af.HasKey(k => new
			{
				k.Id,
				k.FavouriteType,
				k.UserId,
			});
			af.HasIndex(x => x.UserId);
			af.HasIndex(x => x.Id);
		});
	}

	private static readonly Func<DatabaseContext, IEnumerable<uint>> GetMalUserIdsQuery =
		EF.CompileQuery<DatabaseContext, uint>(db => db.MalUsers.TagWith("Query user ids for update checking")
													   .Where(user => user.DiscordUser.Guilds.Any() &&
																	  // Is bitwise to allow executing as SQL
																	  ((user.Features & MalUserFeatures.AnimeList) != 0 ||
																	   (user.Features & MalUserFeatures.MangaList) != 0 ||
																	   (user.Features & MalUserFeatures.Favorites) != 0))
													   .OrderBy(_ => EF.Functions.Random())
													   .Select(user => user.UserId));

	private static readonly Func<DatabaseContext, uint, MalUser?> GetMalUserQuery =
		EF.CompileQuery((DatabaseContext db, uint userId) => db.MalUsers.TagWith("Query user for update checking")
															   .FirstOrDefault(user => user.UserId == userId &&
																					   user.DiscordUser.Guilds.Any() &&
																					   ((user.Features & MalUserFeatures.AnimeList) != 0 ||
																						(user.Features & MalUserFeatures.MangaList) != 0 ||
																						(user.Features & MalUserFeatures.Favorites) != 0)));

	private static readonly Func<DatabaseContext, IEnumerable<uint>> GetShikiUserIdsQuery =
		EF.CompileQuery<DatabaseContext, uint>(db => db.ShikiUsers.TagWith("Query user ids for update checking").Where(u =>
			u.DiscordUser.Guilds.Any() && ((u.Features & ShikiUserFeatures.AnimeList) != 0 ||
										   (u.Features & ShikiUserFeatures.MangaList) != 0 ||
										   (u.Features & ShikiUserFeatures.Favourites) != 0)).OrderBy(_ => EF.Functions.Random()).Select(u => u.Id));

	private static readonly Func<DatabaseContext, uint, ShikiUser?> GetShikiUserQuery =
		EF.CompileQuery((DatabaseContext db, uint userId) => db.ShikiUsers.TagWith("Query user for update checking").FirstOrDefault(u =>
			u.Id == userId && u.DiscordUser.Guilds.Any() && ((u.Features & ShikiUserFeatures.AnimeList) != 0 ||
															 (u.Features & ShikiUserFeatures.MangaList) != 0 ||
															 (u.Features & ShikiUserFeatures.Favourites) != 0)));

	private static readonly Func<DatabaseContext, IEnumerable<uint>> GetAniListUserIdsQuery =
		EF.CompileQuery<DatabaseContext, uint>(db => db.AniListUsers.TagWith("Query user ids for update checking").Where(u =>
														   u.DiscordUser.Guilds.Any() &&
														   ((u.Features & AniListUserFeatures.AnimeList) != 0 ||
															(u.Features & AniListUserFeatures.MangaList) != 0 ||
															(u.Features & AniListUserFeatures.Favourites) != 0 ||
															(u.Features & AniListUserFeatures.Reviews) != 0))
													   .OrderBy(static _ => EF.Functions.Random())
													   .Select(static u => u.Id));

	private static readonly Func<DatabaseContext, uint, AniListUser?> GetAniListUserQuery =
		EF.CompileQuery((DatabaseContext db, uint userId) => db.AniListUsers.TagWith("Query user for update checking").FirstOrDefault(u =>
			u.Id == userId && u.DiscordUser.Guilds.Any() &&
			((u.Features & AniListUserFeatures.AnimeList) != 0 ||
			 (u.Features & AniListUserFeatures.MangaList) != 0 ||
			 (u.Features & AniListUserFeatures.Favourites) != 0 ||
			 (u.Features & AniListUserFeatures.Reviews) != 0)));

	private static readonly Func<DatabaseContext, ulong, DiscordGuild?> GuildByIdQuery = EF.CompileQuery((DatabaseContext db, ulong guildId) =>
		db.DiscordGuilds.TagWith("Get guild by id").FirstOrDefault(g => g.DiscordGuildId == guildId));

	private static readonly Func<DatabaseContext, ulong, DiscordUser?> DiscordUserByIdQuery = EF.CompileQuery((DatabaseContext db, ulong userId) =>
		db.DiscordUsers.TagWith("Get discord user by id").Include(x => x.Guilds).FirstOrDefault(du => du.DiscordUserId == userId));

	private static readonly Func<DatabaseContext, ulong, bool> DiscordUserExistsQuery = EF.CompileQuery((DatabaseContext db, ulong userId) =>
		db.DiscordUsers.TagWith("Check discord user exists").Any(du => du.DiscordUserId == userId));

	public IReadOnlyList<uint> GetMalUserIdsForChecking() => [.. GetMalUserIdsQuery(this)];

	public MalUser? GetMalUserForChecking(uint userId) => GetMalUserQuery(this, userId);

	public IReadOnlyList<uint> GetShikiUserIdsForChecking() => [.. GetShikiUserIdsQuery(this)];

	public ShikiUser? GetShikiUserForChecking(uint userId) => GetShikiUserQuery(this, userId);

	public IReadOnlyList<uint> GetAniListUserIdsForChecking() => [.. GetAniListUserIdsQuery(this)];

	public AniListUser? GetAniListUserForChecking(uint userId) => GetAniListUserQuery(this, userId);

	public DiscordGuild? GetGuildById(ulong guildId) => GuildByIdQuery(this, guildId);

	public DiscordUser? GetDiscordUserById(ulong userId) => DiscordUserByIdQuery(this, userId);

	public bool DiscordUserExists(ulong userId) => DiscordUserExistsQuery(this, userId);
}