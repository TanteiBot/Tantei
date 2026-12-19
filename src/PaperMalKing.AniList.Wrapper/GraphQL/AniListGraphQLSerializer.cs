// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using GraphQL.Client.Serializer.SystemTextJson;
using PaperMalKing.Common.Json;

namespace PaperMalKing.AniList.Wrapper.GraphQL;

internal static class AniListGraphQLSerializer
{
	public static SystemTextJsonSerializer Create() =>
		WebJsonSerializerOptions.CreateReadOnly(AniListGraphQLJsonContext.Default, static options => new SystemTextJsonSerializer(options));
}
