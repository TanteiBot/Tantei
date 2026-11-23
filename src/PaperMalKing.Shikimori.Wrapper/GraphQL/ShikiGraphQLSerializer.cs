// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json;
using GraphQL.Client.Serializer.SystemTextJson;

namespace PaperMalKing.Shikimori.Wrapper.GraphQL;

internal static class ShikiGraphQLSerializer
{
	public static SystemTextJsonSerializer Create()
	{
		var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
		{
			TypeInfoResolver = ShikiGraphQLJsonContext.Default,
		};
		var serializer = new SystemTextJsonSerializer(options);
		options.MakeReadOnly();
		return serializer;
	}
}
