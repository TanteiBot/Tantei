// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Collections.Frozen;
using Microsoft.Extensions.Logging;
using PaperMalKing.Common;

namespace PaperMalKing.Shikimori.UpdateProvider.Achievements;

internal sealed class ShikiAchievementsService
{
	private readonly ILogger<ShikiAchievementsService> _logger;
	private readonly FrozenDictionary<AchievementKey, ShikiAchievement> _achievements;

	public ShikiAchievementsService(NekoFileJson options, ILogger<ShikiAchievementsService> logger)
	{
		this._logger = logger;
		this._achievements = this.CreateFromOptionsValue(options);
	}

	private FrozenDictionary<AchievementKey, ShikiAchievement> CreateFromOptionsValue(NekoFileJson neko)
	{
		if (neko.HumanNames.Count is 0 || neko.Achievements.Count is 0)
		{
			this._logger.DidntFindAnyAchievements();
			return [];
		}

		var achievements = neko.Achievements
			.Where(static item => item.level > 0)
			.ToFrozenDictionary(
				static item => new AchievementKey(item.neko_id, item.level),
				item => new ShikiAchievement(
					item.neko_id,
					item.level,
					item.image,
					DiscordColorHelpers.TryParseHex(item.border_color, out var borderColor) ? borderColor : null,
					item.title_ru,
					item.text_ru,
					item.title_en,
					item.text_en,
					neko.HumanNames.GetValueOrDefault(item.neko_id)));

		if (achievements.Count is 0)
		{
			this._logger.DidntFindAnyAchievements();
			return [];
		}

		this._logger.FoundAchievements(achievements.Count);
		return achievements;
	}

	public ShikiAchievement? GetAchievementOrNull(string id, byte level) => this._achievements.GetValueOrDefault(new(id, level));

	public bool IsAnyAchievementInfoAvailable => this._achievements.Count > 0;

	private readonly record struct AchievementKey(string Id, byte Level);
}