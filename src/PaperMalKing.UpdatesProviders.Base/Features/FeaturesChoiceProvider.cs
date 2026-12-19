// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using NetCord.Rest;
using PaperMalKing.Common;

namespace PaperMalKing.UpdatesProviders.Base.Features;

public sealed class FeaturesChoiceProvider<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] T> : IEnumChoiceProvider<T>
	where T : unmanaged, Enum, IComparable, IConvertible, IFormattable
{
	private FeaturesChoiceProvider()
	{
	}

	public static IEnumerable<ApplicationCommandOptionChoiceProperties> CreateChoices()
	{
		return FeaturesHelper<T>.Features.Select(static x => x.ToApplicationCommandOptionChoice()).ToArray();
	}
}
