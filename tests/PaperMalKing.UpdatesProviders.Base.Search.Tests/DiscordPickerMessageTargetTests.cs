// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using NetCord;
using NetCord.JsonModels;
using NetCord.Rest;

namespace PaperMalKing.UpdatesProviders.Base.Search.Tests;

[SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The task sources are controlled by the test")]
public sealed class DiscordPickerMessageTargetTests
{
	private const ulong ChannelId = 42UL;
	private const ulong GuildId = 1UL;
	private const string MonsterTitle = "Monster";

	[Test]
	public async Task APublicPostUsesTheDiscordChannelDeliveryPath()
	{
		using var handler = new RecordingDiscordHandler();
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var target = new DiscordPickerMessageTarget(_originalInteraction: null!, CreateChannel(restClient));

		await target.SendPublicAsync(new EmbedProperties().WithTitle(MonsterTitle));

		await Assert.That(handler.Method).IsEqualTo(HttpMethod.Post);
		await Assert.That(handler.Path).IsEqualTo($"/api/v10/channels/{ChannelId}/messages");
		await Assert.That(handler.Body).Contains(MonsterTitle);
	}

	[Test]
	public async Task CancellationStopsWaitingForTheDiscordChannelSend()
	{
		using var handler = new RecordingDiscordHandler { PauseResponse = true };
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var target = new DiscordPickerMessageTarget(_originalInteraction: null!, CreateChannel(restClient));
		using var cancellation = new CancellationTokenSource();
		var sending = target.SendPublicAsync(new EmbedProperties().WithTitle(MonsterTitle), cancellation.Token);
		await handler.RequestStarted.Task;

		cancellation.Cancel();
		var cancelled = false;
		try
		{
			await sending;
		}
		catch (OperationCanceledException)
		{
			cancelled = true;
		}
		finally
		{
			handler.AllowResponse.SetResult();
		}

		await Assert.That(cancelled).IsTrue();
	}

	[Test]
	[Arguments(HttpStatusCode.Forbidden, true)]
	[Arguments(HttpStatusCode.InternalServerError, false)]
	public async Task SendPublicAsyncThrowsRestExceptionClassifiedByIsForbidden(HttpStatusCode statusCode, bool expectedIsForbidden)
	{
		using var handler = new RecordingDiscordHandler { StatusCode = statusCode, ResponseBody = "{\"message\":\"error\",\"code\":50013}" };
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var target = new DiscordPickerMessageTarget(_originalInteraction: null!, CreateChannel(restClient));

		var caught = await Assert.ThrowsAsync<RestException>(
			async () => await target.SendPublicAsync(new EmbedProperties().WithTitle(MonsterTitle)));

		await Assert.That(SearchPostFailure.IsForbidden(caught!)).IsEqualTo(expectedIsForbidden);
	}

	private static RestClient CreateRestClient(RestRequestHandler requestHandler)
	{
		return new(new BearerToken("test-token"), new RestClientConfiguration
		{
			RequestHandler = requestHandler,
		});
	}

	private static TextGuildChannel CreateChannel(RestClient restClient)
	{
		return new(new JsonChannel
		{
			Id = ChannelId,
			Type = ChannelType.TextGuildChannel,
		}, GuildId, restClient);
	}

	private sealed class RecordingDiscordHandler : HttpMessageHandler
	{
		public bool PauseResponse { get; init; }

		public HttpStatusCode StatusCode { get; init; } = HttpStatusCode.OK;

		public string ResponseBody { get; init; } =
			"{\"id\":\"1\",\"channel_id\":\"42\",\"author\":{\"id\":\"2\",\"username\":\"Tantei\",\"discriminator\":\"0001\"},\"embeds\":[],\"attachments\":[],\"mentions\":[],\"mention_roles\":[]}";

		public HttpMethod? Method { get; private set; }

		public string? Path { get; private set; }

		public string? Body { get; private set; }

		public TaskCompletionSource RequestStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		public TaskCompletionSource AllowResponse { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			this.Method = request.Method;
			this.Path = request.RequestUri?.AbsolutePath;
			this.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
			this.RequestStarted.SetResult();
			if (this.PauseResponse)
			{
				await this.AllowResponse.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
			}

			return new(this.StatusCode)
			{
				Content = new StringContent(this.ResponseBody, Encoding.UTF8, "application/json"),
			};
		}
	}
}
