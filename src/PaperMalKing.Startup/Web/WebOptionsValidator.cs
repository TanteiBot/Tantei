// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Options;

namespace PaperMalKing.Startup.Web;

[OptionsValidator]
public sealed partial class WebOptionsValidator : IValidateOptions<WebOptions>;
