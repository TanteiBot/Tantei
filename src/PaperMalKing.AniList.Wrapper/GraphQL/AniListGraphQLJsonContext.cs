// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json.Serialization;
using GraphQL;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Enums;
using PaperMalKing.AniList.Wrapper.Abstractions.Models.Responses;

namespace PaperMalKing.AniList.Wrapper.GraphQL;

[JsonSerializable(typeof(GraphQLRequest))]
[JsonSerializable(typeof(GraphQLResponse<InitialUserInfoResponse>))]
[JsonSerializable(typeof(GraphQLResponse<CheckForUpdatesResponse>))]
[JsonSerializable(typeof(GraphQLResponse<FavouritesResponse>))]
[JsonSerializable(typeof(GraphQLResponse<MediaSearchResponse>))]
[JsonSerializable(typeof(GraphQLResponse<MediaByIdResponse>))]
[JsonSerializable(typeof(UserInitialInfoVariables))]
[JsonSerializable(typeof(CheckForUpdatesVariables))]
[JsonSerializable(typeof(FavouritesInfoVariables))]
[JsonSerializable(typeof(MediaByIdVariables))]
[JsonSerializable(typeof(Dictionary<string, object?>))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(ListType))]
[JsonSerializable(typeof(MediaFormat[]))]
[JsonSerializable(typeof(uint))]
internal sealed partial class AniListGraphQLJsonContext : JsonSerializerContext;