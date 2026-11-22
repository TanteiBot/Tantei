// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

namespace PaperMalKing.Startup.Web;

public static class DataProtectionKeysDirectory
{
	private const string DirectoryName = "dataprotection-keys";

	public static string Resolve(string? configured, string configDirectory, string dataDirectory)
	{
		var legacy = Path.Combine(configDirectory, DirectoryName);
		var keysDirectory = configured ?? (Directory.Exists(legacy) ? legacy : Path.Combine(dataDirectory, DirectoryName));
		Directory.CreateDirectory(keysDirectory);
		return keysDirectory;
	}
}
