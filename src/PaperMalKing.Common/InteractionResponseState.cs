// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.Common;

public sealed class InteractionResponseState
{
	public bool IsDeferred { get; private set; }

	public void MarkDeferred()
	{
		this.IsDeferred = true;
	}
}
