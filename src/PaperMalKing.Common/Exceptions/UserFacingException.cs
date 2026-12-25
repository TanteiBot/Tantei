// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.Common.Exceptions;

public abstract class UserFacingException(string message, string? title = null) : TanteiException(message)
{
	public string? Title { get; } = title;
}
