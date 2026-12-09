// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaperMalKing.Startup.Options;

namespace PaperMalKing.Startup.Web.Tokens;

public sealed class DiscordTokenRefreshService(DiscordOAuthTokenStore _tokenStore,
											   IOptions<DiscordOptions> _discordOptions,
											   TimeProvider _timeProvider,
											   ILogger<DiscordTokenRefreshService> _logger,
											   HttpMessageHandler? httpMessageHandler = null) : IDisposable
{
	private const string InvalidGrantError = "invalid_grant";

	private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);

	private readonly ConcurrentDictionary<ulong, SemaphoreSlim> _locks = new();

	private readonly HttpClient _httpClient =
		new(httpMessageHandler ?? new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
		{
			BaseAddress = new(DiscordApiConstants.BaseUrl),
		};

	private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
	{
		try
		{
			var payload = await response.Content.ReadFromJsonAsync(DiscordRestJsonContext.Default.ErrorPayload, cancellationToken);
			return payload?.Error;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public async Task<DiscordAccessTokenResult> GetValidAccessTokenAsync(ulong discordUserId, CancellationToken cancellationToken)
	{
		var stored = _tokenStore.Get(discordUserId);
		if (stored is null)
		{
			return DiscordAccessTokenResult.ReauthRequired;
		}

		if (stored.ExpiresAt - _timeProvider.GetUtcNow() > RefreshMargin)
		{
			return DiscordAccessTokenResult.Valid(stored.AccessToken);
		}

		var semaphore = this._locks.GetOrAdd(discordUserId, static _ => new(1, 1));
		await semaphore.WaitAsync(cancellationToken);
		try
		{
			var current = _tokenStore.Get(discordUserId);
			if (current is null)
			{
				return DiscordAccessTokenResult.ReauthRequired;
			}

			if (current.ExpiresAt - _timeProvider.GetUtcNow() > RefreshMargin)
			{
				return DiscordAccessTokenResult.Valid(current.AccessToken);
			}

			try
			{
				return await this.RefreshAsync(discordUserId, current.RefreshToken, cancellationToken);
			}
			catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException or JsonException) && !cancellationToken.IsCancellationRequested)
			{
				_logger.DiscordTokenRefreshUnreachable(ex, discordUserId);
				return DiscordAccessTokenResult.DiscordUnavailable;
			}
		}
		finally
		{
			semaphore.Release();
		}
	}

	private async Task<DiscordAccessTokenResult> RefreshAsync(ulong discordUserId, string refreshToken, CancellationToken cancellationToken)
	{
		using var content = new FormUrlEncodedContent(new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["client_id"] = _discordOptions.Value.ClientId,
			["client_secret"] = _discordOptions.Value.ClientSecret,
			["grant_type"] = "refresh_token",
			["refresh_token"] = refreshToken,
		});

		using var response = await this._httpClient.PostAsync(new Uri("oauth2/token", UriKind.Relative), content, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			if (response.StatusCode == HttpStatusCode.BadRequest)
			{
				var error = await TryReadErrorAsync(response, cancellationToken);
				if (string.Equals(error, InvalidGrantError, StringComparison.Ordinal))
				{
					_logger.DiscardingUnusableDiscordToken(discordUserId, error);
					_tokenStore.Delete(discordUserId);
					return DiscordAccessTokenResult.ReauthRequired;
				}
			}

			_logger.TransientDiscordTokenRefreshFailure(discordUserId, response.StatusCode);
			return DiscordAccessTokenResult.DiscordUnavailable;
		}

		var payload = await response.Content.ReadFromJsonAsync(DiscordRestJsonContext.Default.TokenPayload, cancellationToken);
		if (payload is null)
		{
			_logger.TransientDiscordTokenRefreshFailure(discordUserId, response.StatusCode);
			return DiscordAccessTokenResult.DiscordUnavailable;
		}

		var expiresAt = _timeProvider.GetUtcNow().AddSeconds(payload.ExpiresIn);
		_tokenStore.Save(discordUserId, payload.AccessToken, payload.RefreshToken, expiresAt);
		return DiscordAccessTokenResult.Valid(payload.AccessToken);
	}

	public void Dispose()
	{
		this._httpClient.Dispose();
		foreach (var semaphore in this._locks.Values)
		{
			semaphore.Dispose();
		}
	}

	internal sealed record TokenPayload(
		[property: JsonPropertyName("access_token")] string AccessToken,
		[property: JsonPropertyName("refresh_token")] string RefreshToken,
		[property: JsonPropertyName("expires_in")] int ExpiresIn);

	internal sealed record ErrorPayload([property: JsonPropertyName("error")] string? Error);
}
