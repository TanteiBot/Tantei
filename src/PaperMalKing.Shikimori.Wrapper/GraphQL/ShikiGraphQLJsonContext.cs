// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json.Serialization;
using GraphQL;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models;
using PaperMalKing.Shikimori.Wrapper.Abstractions.Models.Media;
using PaperMalKing.Shikimori.Wrapper.Responses;

namespace PaperMalKing.Shikimori.Wrapper.GraphQL;

[JsonSerializable(typeof(GraphQLRequest))]
[JsonSerializable(typeof(GraphQLResponse<UserInfoResponse>))]
[JsonSerializable(typeof(GraphQLResponse<MediaResponse<AnimeMedia>>))]
[JsonSerializable(typeof(GraphQLResponse<MediaResponse<MangaMedia>>))]
[JsonSerializable(typeof(GraphQLResponse<FavouritesInfo>))]
[JsonSerializable(typeof(GraphQLResponse<MediaResponse<AnimeSearchMedia>>))]
[JsonSerializable(typeof(GraphQLResponse<MediaResponse<MangaSearchMedia>>))]
[JsonSerializable(typeof(UserByNicknameVariables))]
[JsonSerializable(typeof(MediaByIdsVariables))]
[JsonSerializable(typeof(MediaSearchVariables))]
[JsonSerializable(typeof(Dictionary<string, object?>))]
[JsonSerializable(typeof(string))]
internal sealed partial class ShikiGraphQLJsonContext : JsonSerializerContext;
