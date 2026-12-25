// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.JsonModels;
using NetCord.Rest;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;
using PaperMalKing.Common;
using PaperMalKing.Common.Exceptions;
using PaperMalKing.Startup.Commands;

namespace Tantei.Tests;

public sealed class TanteiCommandResultHandlerTests
{
	private const ulong ApplicationId = 100UL;
	private const ulong InteractionId = 200UL;
	private const ulong UserId = 300UL;
	private const string InteractionToken = "interaction-token";
	private const string CommandName = "test-command";
	private const string EmbedsProperty = "embeds";
	private const string TitleProperty = "title";
	private const string DescriptionProperty = "description";

	[Test]
	public async Task SuccessResultLogsWithoutSendingResponse()
	{
		using var handler = new RecordingHandler();
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var resultHandler = new TanteiCommandResultHandler();
		var logger = new RecordingLogger<TanteiCommandResultHandler>();
		await using var services = CreateServices(deferred: false);

		await resultHandler.HandleResultAsync(TestSuccessResult.Instance, CreateContext(restClient), client: null, logger, services);

		await Assert.That(handler.Requests).IsEmpty();
		await Assert.That(logger.Entries).IsNotEmpty();
		await Assert.That(logger.Entries[0].Level).IsEqualTo(LogLevel.Debug);
	}

	[Test]
	public async Task UserFacingExceptionWithDefaultTitleSendsEphemeralCallback()
	{
		using var handler = new RecordingHandler();
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var resultHandler = new TanteiCommandResultHandler();
		var logger = new RecordingLogger<TanteiCommandResultHandler>();
		await using var services = CreateServices(deferred: false);
		var callbacks = new List<InteractionCallbackProperties>();
		var result = new TestExceptionResult(new TestUserFacingException("invalid argument"));

		await resultHandler.HandleResultAsync(result, CreateContext(restClient, callbacks), client: null, logger, services);

		await Assert.That(handler.Requests).IsEmpty();
		var message = GetSingleMessage(callbacks);
		var embed = message.Embeds!.Single();
		await Assert.That(message.Flags).IsEqualTo(MessageFlags.Ephemeral);
		await Assert.That(embed.Title).IsEqualTo("Error occured");
		await Assert.That(embed.Description).IsEqualTo("invalid argument");
	}

	[Test]
	public async Task UserFacingExceptionWithCustomTitleUsesCustomTitle()
	{
		using var handler = new RecordingHandler();
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var resultHandler = new TanteiCommandResultHandler();
		var logger = new RecordingLogger<TanteiCommandResultHandler>();
		await using var services = CreateServices(deferred: false);
		var callbacks = new List<InteractionCallbackProperties>();
		var result = new TestExceptionResult(new TestUserFacingException("nothing matched", "Not Found"));

		await resultHandler.HandleResultAsync(result, CreateContext(restClient, callbacks), client: null, logger, services);

		await Assert.That(handler.Requests).IsEmpty();
		var embed = GetSingleMessage(callbacks).Embeds!.Single();
		await Assert.That(embed.Title).IsEqualTo("Not Found");
		await Assert.That(embed.Description).IsEqualTo("nothing matched");
	}

	[Test]
	public async Task UnexpectedExceptionSendsUnknownErrorEmbedAndLogsError()
	{
		using var handler = new RecordingHandler();
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var resultHandler = new TanteiCommandResultHandler();
		var logger = new RecordingLogger<TanteiCommandResultHandler>();
		await using var services = CreateServices(deferred: false);
		var callbacks = new List<InteractionCallbackProperties>();
		var result = new TestExceptionResult(new InvalidOperationException("boom"));

		await resultHandler.HandleResultAsync(result, CreateContext(restClient, callbacks), client: null, logger, services);

		await Assert.That(handler.Requests).IsEmpty();
		var embed = GetSingleMessage(callbacks).Embeds!.Single();
		await Assert.That(embed.Title).IsEqualTo("Unknown Error");
		await Assert.That(embed.Description).IsEqualTo(EmbedTemplate.UnknownErrorEmbed.Description);
		await Assert.That(logger.Entries.Exists(static e => e.Level == LogLevel.Error)).IsTrue();
	}

	[Test]
	public async Task FailResultSendsErrorEmbedWithFailureMessage()
	{
		using var handler = new RecordingHandler();
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var resultHandler = new TanteiCommandResultHandler();
		var logger = new RecordingLogger<TanteiCommandResultHandler>();
		await using var services = CreateServices(deferred: false);
		var callbacks = new List<InteractionCallbackProperties>();
		var result = new TestFailResult("Missing required permission.");

		await resultHandler.HandleResultAsync(result, CreateContext(restClient, callbacks), client: null, logger, services);

		await Assert.That(handler.Requests).IsEmpty();
		var message = GetSingleMessage(callbacks);
		var embed = message.Embeds!.Single();
		await Assert.That(message.Flags).IsEqualTo(MessageFlags.Ephemeral);
		await Assert.That(embed.Title).IsEqualTo("Error occured");
		await Assert.That(embed.Description).IsEqualTo("Missing required permission.");
	}

	[Test]
	public async Task DeferredInteractionModifiesOriginalResponse()
	{
		using var handler = new RecordingHandler
		{
			ResponseBody = """
				{
					"id": "1",
					"channel_id": "2",
					"author": { "id": "100", "username": "Tantei", "discriminator": "0001" },
					"embeds": [],
					"attachments": [],
					"mentions": [],
					"mention_roles": []
				}
				""",
		};
		using var requestHandler = new RestRequestHandler(handler, disposeHandler: false);
		using var restClient = CreateRestClient(requestHandler);
		var resultHandler = new TanteiCommandResultHandler();
		var logger = new RecordingLogger<TanteiCommandResultHandler>();
		await using var services = CreateServices(deferred: true);
		var result = new TestUserFacingException("deferred error", "Deferred Title");

		await resultHandler.HandleResultAsync(new TestExceptionResult(result), CreateContext(restClient), client: null, logger, services);

		var request = handler.Requests.Single();
		await Assert.That(request.Method).IsEqualTo(HttpMethod.Patch);
		await Assert.That(request.Path).IsEqualTo($"/api/v10/webhooks/{ApplicationId}/{InteractionToken}/messages/@original");

		using var doc = JsonDocument.Parse(request.Body!);
		var embed = doc.RootElement.GetProperty(EmbedsProperty)[0];
		await Assert.That(embed.GetProperty(TitleProperty).GetString()).IsEqualTo("Deferred Title");
		await Assert.That(embed.GetProperty(DescriptionProperty).GetString()).IsEqualTo("deferred error");
	}

	private static InteractionMessageProperties GetSingleMessage(List<InteractionCallbackProperties> callbacks)
	{
		return ((InteractionCallbackProperties<InteractionMessageProperties>)callbacks.Single()).Data;
	}

	private static ServiceProvider CreateServices(bool deferred)
	{
		var services = new ServiceCollection();
		var state = new InteractionResponseState();
		if (deferred)
		{
			state.MarkDeferred();
		}

		services.AddSingleton(state);
		return services.BuildServiceProvider();
	}

	private static RestClient CreateRestClient(RestRequestHandler requestHandler)
	{
		return new(new BearerToken("test-token"), new RestClientConfiguration
		{
			RequestHandler = requestHandler,
		});
	}

	private static ApplicationCommandContext CreateContext(RestClient restClient, List<InteractionCallbackProperties>? callbacks = null)
	{
		var jsonInteraction = new JsonInteraction
		{
			Id = InteractionId,
			ApplicationId = ApplicationId,
			Token = InteractionToken,
			Type = InteractionType.ApplicationCommand,
			Version = 1,
			Channel = new JsonChannel
			{
				Id = 1UL,
				Type = ChannelType.DMChannel,
			},
			Entitlements = [],
			User = new JsonUser
			{
				Id = UserId,
				Username = "tester",
				Discriminator = 1,
			},
			Data = new JsonInteractionData
			{
				Id = 1UL,
				Name = CommandName,
				Type = ApplicationCommandType.ChatInput,
			},
		};
		var interaction = new SlashCommandInteraction(
			jsonInteraction,
			guild: null,
			sendResponseAsync: (_, callback, _, _, _) =>
			{
				callbacks?.Add(callback);
				return Task.FromResult<InteractionCallbackResponse?>(null);
			},
			restClient);
		return new(interaction, client: null!);
	}

	private sealed record RecordedRequest(HttpMethod Method, string? Path, string? Body);

	private sealed class RecordingHandler : HttpMessageHandler
	{
		public List<RecordedRequest> Requests { get; } = [];

		public string ResponseBody { get; init; } = "{}";

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			var body = request.Content is null
				? null
				: await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
			this.Requests.Add(new(request.Method, request.RequestUri?.AbsolutePath, body));

			return new(HttpStatusCode.OK)
			{
				Content = new StringContent(this.ResponseBody, Encoding.UTF8, "application/json"),
			};
		}
	}

	private sealed class TestSuccessResult : IExecutionResult
	{
		public static readonly TestSuccessResult Instance = new();
	}

	private sealed class TestUserFacingException(string message, string? title = null) : UserFacingException(message, title);

	private sealed class TestFailResult(string message) : IFailResult
	{
		public string Message { get; } = message;
	}

	private sealed class TestExceptionResult(Exception exception) : IExceptionResult
	{
		public Exception Exception { get; } = exception;

		public string Message => this.Exception.Message;
	}
}
