// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Options;

namespace PaperMalKing.AniList.UpdateProvider;

[OptionsValidator]
internal sealed partial class AniListOptionsValidator : IValidateOptions<AniListOptions>;
