// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Rest;
using PaperMalKing.UpdatesProviders.Base;

namespace PaperMalKing.Startup.Data;

internal sealed class UpdatePoster(ILogger<UpdatePoster> _logger, TextChannel _channel) : IDisposable
{
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	public Task PreparePostingUpdatesAsync() => this._semaphore.WaitAsync();

	public int FinishPostingUpdates() => this._semaphore.Release();

	public async Task<RestMessage> PostUpdateAsync(UpdateContents update)
	{
		var embed = update.Embed;
		_logger.PostingUpdate(_channel, embed);

		var attachments = new List<AttachmentProperties>(update.Files.Length);
		var disposables = new List<IDisposable>(update.Files.Length);

		try
		{
			foreach (var updateFile in update.Files)
			{
				var stream = new ReadOnlyMemoryStream(updateFile.Content);
				disposables.Add(stream);
				attachments.Add(new(updateFile.Filename, stream));
			}

			return await _channel.SendMessageAsync(new MessageProperties
			{
				Embeds = [embed],
				Attachments = attachments,
			});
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
