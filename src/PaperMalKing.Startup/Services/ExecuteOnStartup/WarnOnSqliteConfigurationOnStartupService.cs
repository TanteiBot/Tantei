// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Services.ExecuteOnStartup;

internal sealed class WarnOnSqliteConfigurationOnStartupService(int _sqliteConfigResultCode, ILogger<WarnOnSqliteConfigurationOnStartupService> _logger) : IExecuteOnStartupService
{
	[SuppressMessage("Performance", "CA1848:Use the LoggerMessage delegates", Justification = "Used once")]
	public Task ExecuteAsync(CancellationToken cancellationToken)
	{
		if (_sqliteConfigResultCode != SQLitePCL.raw.SQLITE_OK)
		{
			_logger.LogWarning("Failed to switch SQLite to multi-thread mode, sqlite3_config returned {SqliteResultCode}. SQLite stays in serialized mode", _sqliteConfigResultCode);
		}

		return Task.CompletedTask;
	}
}
