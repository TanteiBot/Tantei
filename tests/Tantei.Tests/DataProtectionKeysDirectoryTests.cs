// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using PaperMalKing.Startup.Web;

namespace Tantei.Tests;

public sealed class DataProtectionKeysDirectoryTests
{
	private const string KeysDirectoryName = "dataprotection-keys";

	[Test]
	public async Task FreshInstallKeepsKeysUnderDataDirectory()
	{
		using var root = new TempRoot();

		var resolved = DataProtectionKeysDirectory.Resolve(configured: null, root.ConfigDirectory, root.DataDirectory);

		await Assert.That(resolved).IsEqualTo(Path.Combine(root.DataDirectory, KeysDirectoryName));
		await Assert.That(Directory.Exists(resolved)).IsTrue();
		await Assert.That(Directory.Exists(Path.Combine(root.ConfigDirectory, KeysDirectoryName))).IsFalse();
	}

	[Test]
	public async Task ExistingLegacyConfigDirectoryIsKept()
	{
		using var root = new TempRoot();
		var legacy = Directory.CreateDirectory(Path.Combine(root.ConfigDirectory, KeysDirectoryName)).FullName;

		var resolved = DataProtectionKeysDirectory.Resolve(configured: null, root.ConfigDirectory, root.DataDirectory);

		await Assert.That(resolved).IsEqualTo(legacy);
		await Assert.That(Directory.Exists(Path.Combine(root.DataDirectory, KeysDirectoryName))).IsFalse();
	}

	[Test]
	public async Task ConfiguredDirectoryWinsAndIsCreated()
	{
		using var root = new TempRoot();
		Directory.CreateDirectory(Path.Combine(root.ConfigDirectory, KeysDirectoryName));
		var configured = Path.Combine(root.Path, "custom-keys");

		var resolved = DataProtectionKeysDirectory.Resolve(configured, root.ConfigDirectory, root.DataDirectory);

		await Assert.That(resolved).IsEqualTo(configured);
		await Assert.That(Directory.Exists(configured)).IsTrue();
	}

	private sealed class TempRoot : IDisposable
	{
		public TempRoot()
		{
			this.Path = Directory.CreateTempSubdirectory("tantei-dp-").FullName;
			this.ConfigDirectory = Directory.CreateDirectory(System.IO.Path.Combine(this.Path, "config")).FullName;
			this.DataDirectory = Directory.CreateDirectory(System.IO.Path.Combine(this.Path, "data")).FullName;
		}

		public string Path { get; }

		public string ConfigDirectory { get; }

		public string DataDirectory { get; }

		public void Dispose() => Directory.Delete(this.Path, recursive: true);
	}
}
