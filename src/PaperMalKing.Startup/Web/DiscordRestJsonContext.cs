// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Text.Json;
using System.Text.Json.Serialization;
using PaperMalKing.Startup.Web.Guilds;
using PaperMalKing.Startup.Web.Tokens;

namespace PaperMalKing.Startup.Web;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(IReadOnlyList<DiscordUserGuildsClient.PartialGuildPayload>))]
[JsonSerializable(typeof(DiscordTokenRefreshService.TokenPayload))]
[JsonSerializable(typeof(DiscordTokenRefreshService.ErrorPayload))]
internal sealed partial class DiscordRestJsonContext : JsonSerializerContext;
