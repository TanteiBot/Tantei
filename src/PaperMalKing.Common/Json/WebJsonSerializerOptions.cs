// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace PaperMalKing.Common.Json;

public static class WebJsonSerializerOptions
{
	public static T CreateReadOnly<T>(IJsonTypeInfoResolver resolver, Func<JsonSerializerOptions, T> consumerFactory)
	{
		ArgumentNullException.ThrowIfNull(consumerFactory);
		var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
		{
			TypeInfoResolver = resolver,
		};
		var consumer = consumerFactory(options);
		options.MakeReadOnly();
		return consumer;
	}
}
