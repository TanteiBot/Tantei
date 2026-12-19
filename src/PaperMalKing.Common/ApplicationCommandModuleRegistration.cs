// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using NetCord.Services.ApplicationCommands;

namespace PaperMalKing.Common;

public sealed record ApplicationCommandModuleRegistration(Action<ApplicationCommandService<ApplicationCommandContext>> Register);
