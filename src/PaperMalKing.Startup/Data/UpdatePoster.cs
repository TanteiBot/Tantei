// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using DSharpPlus.Entities;
using Microsoft.Extensions.Logging;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Data;

internal sealed class UpdatePoster(ILogger<UpdatePoster> _logger, DiscordChannel _channel) : IDisposable
{
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	public Task PreparePostingUpdatesAsync() => this._semaphore.WaitAsync();

	public int FinishPostingUpdates() => this._semaphore.Release();

	public async Task<DiscordMessage> PostUpdateAsync(UpdateContents update)
	{
		var embed = update.EmbedBuilder.Build();
		_logger.PostingUpdate(_channel, embed);

		var dmb = new DiscordMessageBuilder
		{
			Embed = embed,
		};

		List<IDisposable> disposables = [];

		try
		{
			foreach (var updateFile in update.Files)
			{
				var stream = new ReadOnlyMemoryStream(updateFile.Content);
				disposables.Add(stream);
				dmb.AddFile(updateFile.Filename, stream);
			}

			return await _channel.SendMessageAsync(dmb);
		}
		finally
		{
			foreach (var disposable in disposables)
			{
				disposable.Dispose();
			}
		}
	}

	public void Dispose()
	{
		this._semaphore.Dispose();
	}
}