// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.UpdatesProviders.Base;

public sealed class EnumChoiceProvider<TChoiceProvider, TEnum> : IChoicesProvider<ApplicationCommandContext>
	where TChoiceProvider : IEnumChoiceProvider<TEnum>
	where TEnum : unmanaged, Enum, IComparable, IConvertible, IFormattable
{
	private static IEnumerable<ApplicationCommandOptionChoiceProperties>? Choices =>
		Volatile.Read(ref field) ?? Interlocked.CompareExchange(ref field, TChoiceProvider.CreateChoices(), comparand: null) ?? field;

	public ValueTask<IEnumerable<ApplicationCommandOptionChoiceProperties>?> GetChoicesAsync(SlashCommandParameter<ApplicationCommandContext> parameter)
	{
		return ValueTask.FromResult(Choices);
	}
}
