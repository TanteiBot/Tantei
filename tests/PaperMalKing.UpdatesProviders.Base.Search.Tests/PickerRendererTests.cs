// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Globalization;
using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search.Tests;

public sealed class PickerRendererTests
{
	private const string ProviderDisplayName = "MyAnimeList";
	private const int ExpectedComponentCount = 2;
	private const int NextButtonIndex = 2;
	private static readonly Guid SearchId = SearchTestIdentity.Value;

	[Test]
	public async Task RendersTwentyFiveResultsAndCorrectPageBoundaries()
	{
		var snapshot = PickerSnapshot.Create([.. Enumerable.Range(1, 26).Select(Result)]);

		var first = PickerRenderer.Render(snapshot, SearchId, page: 0, ProviderDisplayName);
		var last = PickerRenderer.Render(snapshot, SearchId, page: 1, ProviderDisplayName);
		var firstSelect = (StringMenuProperties)first.Components[0];
		var firstButtons = ((ActionRowProperties)first.Components[1]).Cast<ButtonProperties>().ToArray();
		var lastSelect = (StringMenuProperties)last.Components[0];
		var lastButtons = ((ActionRowProperties)last.Components[1]).Cast<ButtonProperties>().ToArray();

		await Assert.That(first.Components.Count).IsEqualTo(ExpectedComponentCount);
		await Assert.That(firstSelect.Count).IsEqualTo(PickerRenderer.PageSize);
		await Assert.That(lastSelect).HasSingleItem();
		await Assert.That(firstButtons[0].Disabled).IsTrue();
		await Assert.That(firstButtons[1].Label).IsEqualTo($"Page 1/{ExpectedComponentCount.ToString(CultureInfo.InvariantCulture)}");
		await Assert.That(firstButtons[NextButtonIndex].Disabled).IsFalse();
		await Assert.That(lastButtons[0].Disabled).IsFalse();
		await Assert.That(lastButtons[1].Label).IsEqualTo($"Page 2/{ExpectedComponentCount.ToString(CultureInfo.InvariantCulture)}");
		await Assert.That(lastButtons[NextButtonIndex].Disabled).IsTrue();
	}

	[Test]
	public async Task ProviderBuiltDescriptionAndEveryComponentValueStayWithinDiscordLimits()
	{
		var longTitle = string.Concat(Enumerable.Repeat("é", 100));
		var snapshot = PickerSnapshot.Create(
		[
			new(42U, longTitle, MatchRank.Primary, "TV · 2004 · ★ 8.88 · 1.4M members", static (_, _) => Task.FromResult(new EmbedProperties())),
		]);

		var view = PickerRenderer.Render(snapshot, SearchId, page: 0, ProviderDisplayName);
		var select = (StringMenuProperties)view.Components[0];
		var option = select.Single();

		await Assert.That(option.Label.Length).IsLessThanOrEqualTo(PickerRenderer.OptionLabelLimit);
		await Assert.That(option.Label.EndsWith('…', StringComparison.Ordinal)).IsTrue();
		await Assert.That(option.Value).IsEqualTo("0");
		await Assert.That(option.Description).IsEqualTo("TV · 2004 · ★ 8.88 · 1.4M members");
		await Assert.That(option.Description!.Length).IsLessThanOrEqualTo(PickerRenderer.OptionDescriptionLimit);
		await Assert.That(select.CustomId.Length).IsLessThanOrEqualTo(PickerRenderer.CustomIdLimit);
		await Assert.That(select.Placeholder!.Length).IsLessThanOrEqualTo(PickerRenderer.PlaceholderLimit);
		await Assert.That(view.Components.Count).IsLessThanOrEqualTo(PickerRenderer.ActionRowsLimit);
		await Assert.That(view.Components.OfType<ActionRowProperties>().All(static row => !row.Skip(PickerRenderer.ComponentsPerRowLimit).Any())).IsTrue();
	}

	[Test]
	public async Task AnOverlongProviderDescriptionIsTruncatedToTheDiscordLimit()
	{
		var description = string.Concat(Enumerable.Repeat("word · ", 40));
		var snapshot = PickerSnapshot.Create([new SearchResult(1U, "Title", MatchRank.Primary, description, static (_, _) => Task.FromResult(new EmbedProperties()))]);

		var view = PickerRenderer.Render(snapshot, SearchId, page: 0, ProviderDisplayName);
		var option = ((StringMenuProperties)view.Components[0]).Single();

		await Assert.That(option.Description!.Length).IsLessThanOrEqualTo(PickerRenderer.OptionDescriptionLimit);
		await Assert.That(option.Description.EndsWith('…', StringComparison.Ordinal)).IsTrue();
	}

	[Test]
	public async Task AnAstralBaseFollowedByCombiningMarksAtTheCutoffStaysValidUtf16()
	{
		const int paddingLength = 96;
		const int tailLength = 40;
		var title = new string('a', paddingLength) + "𝐀́́" + new string('b', tailLength);
		var snapshot = PickerSnapshot.Create([new SearchResult(1U, title, MatchRank.Primary, "TV · 1 members", static (_, _) => Task.FromResult(new EmbedProperties()))]);

		var view = PickerRenderer.Render(snapshot, SearchId, page: 0, ProviderDisplayName);
		var label = ((StringMenuProperties)view.Components[0]).Single().Label;

		await Assert.That(label.Length).IsLessThanOrEqualTo(PickerRenderer.OptionLabelLimit);
		await Assert.That(label.IsNormalized()).IsTrue();
		await Assert.That(label.EndsWith('…', StringComparison.Ordinal)).IsTrue();
	}

	private static SearchResult Result(int id) => new(
		(uint)id,
		$"Result {id.ToString(CultureInfo.InvariantCulture)}",
		MatchRank.Contains,
		"TV",
		static (_, _) => Task.FromResult(new EmbedProperties()));
}
