// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PaperMalKing.Common.Json;

/// <summary>
/// This converter tries to pool string from incoming json if possible.
/// It is intended to work on small strings only (smaller or equal to <see cref="MaxLengthLimit"/> chars)
/// If input string is escaped, or length in bytes exceed 256, it isn't pooled, and is just allocated.
/// </summary>
public sealed class StringPoolingJsonConverter : JsonConverter<string>
{
	private const int MaxLengthLimit = 256;

	private static readonly HashSet<string> StringPool = new(StringComparer.Ordinal);

	private static readonly ReaderWriterLockSlim ReaderWriterLock = new(LockRecursionPolicy.NoRecursion);

	public static string ReadStringOrGetFromPool(ref Utf8JsonReader reader) => ReadStringOrGetFromPool(ref reader, StringPool, ReaderWriterLock);

	/// <param name="reader">The reader.</param>
	/// <param name="stringPool">Pool to pool to or from value.</param>
	/// <param name="readerWriterLock">lock controlling access to string pool.</param>
	/// <remarks>
	/// Uses ref in order to not copy struct when invoking <see cref="Utf8JsonReader.GetString"/> in unhappy paths.
	/// </remarks>
	public static string ReadStringOrGetFromPool(scoped ref Utf8JsonReader reader, HashSet<string> stringPool, ReaderWriterLockSlim readerWriterLock)
	{
		Debug.Assert(reader.TokenType == JsonTokenType.String, "Must be a string");
		if (reader.ValueIsEscaped || (reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length) > MaxLengthLimit)
		{
			return reader.GetString()!;
		}

		scoped Span<char> chars = stackalloc char[MaxLengthLimit];
		var charsWritten = reader.CopyString(chars);
		var searchValue = chars[..charsWritten];

		readerWriterLock.EnterReadLock();
		try
		{
			if (stringPool.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(searchValue, out var existing))
			{
				return existing;
			}
		}
		finally
		{
			readerWriterLock.ExitReadLock();
		}

		readerWriterLock.EnterWriteLock();
		try
		{
			var alternateLookup = stringPool.GetAlternateLookup<ReadOnlySpan<char>>();
			if (!alternateLookup.TryGetValue(searchValue, out var result))
			{
				result = new(searchValue);
				_ = stringPool.Add(result);
			}

			return result;
		}
		finally
		{
			readerWriterLock.ExitWriteLock();
		}
	}

	public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		return ReadStringOrGetFromPool(ref reader, StringPool, ReaderWriterLock);
	}

	public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
	{
	}
}