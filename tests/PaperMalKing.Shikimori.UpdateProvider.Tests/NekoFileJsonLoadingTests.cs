// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PaperMalKing.Shikimori.UpdateProvider.Achievements;
using PaperMalKing.Shikimori.UpdateProvider.Installer;

namespace PaperMalKing.Shikimori.UpdateProvider.Tests;

public sealed class NekoFileJsonLoadingTests
{
	private const byte Level = 2;

	[Test]
	public async Task AddShikimoriLoadsAchievementsFromNekoFile()
	{
		var path = Path.Join(Path.GetTempPath(), $"neko-{Guid.NewGuid():N}.json");
		await File.WriteAllTextAsync(path, """
			{"HumanNames":{"animelist":"Anime list"},
			"Achievements":[
			{"neko_id":"animelist","level":0,"image":"/assets/achievements/animelist.png","border_color":"#123456",
			"title_en":"Watcher","title_ru":"Зритель","text_en":"Watched a lot","text_ru":"Посмотрел много"},
			{"neko_id":"animelist","level":2,"image":"/assets/achievements/animelist.png","border_color":"#123456",
			"title_en":"Watcher","title_ru":"Зритель","text_en":"Watched a lot","text_ru":"Посмотрел много"}]}
			""", TestContext.Current!.Execution.CancellationToken);
		try
		{
			var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
			{
				["Shikimori:DelayBetweenChecksInMilliseconds"] = "1000",
				["Shikimori:PathToAchievementsJson"] = path,
			}).Build();
			var services = new ServiceCollection();
			services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
			services.AddShikimori(configuration);
			await using var provider = services.BuildServiceProvider();

			var achievements = provider.GetRequiredService<ShikiAchievementsService>();

			var achievement = achievements.GetAchievementOrNull("animelist", Level);
			await Assert.That(achievement).IsNotNull();
			await Assert.That(achievement!.TitleEnglish).IsEqualTo("Watcher");
			await Assert.That(achievement.HumanName).IsEqualTo("Anime list");
			await Assert.That(achievement.Image).IsEqualTo("/assets/achievements/animelist.png");
			await Assert.That(achievements.GetAchievementOrNull("animelist", 0)).IsNull();
		}
		finally
		{
			File.Delete(path);
		}
	}
}
