// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Net;
using System.Text;
using System.Text.Json;
using GraphQL.Client.Abstractions.Websocket;
using GraphQL.Client.Http;

namespace Tantei.TestSupport;

public sealed class GraphQlStubEndpoint : IDisposable
{
	private readonly FakeHttpMessageHandler _handler;
	private readonly HttpClient _httpClient;
	private JsonDocument? _requestBody;

	public GraphQlStubEndpoint(string responseJson, Uri endPoint, IGraphQLWebsocketJsonSerializer serializer)
	{
		this._handler = new FakeHttpMessageHandler(async (request, cancellationToken) =>
		{
			this._requestBody = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(responseJson, Encoding.UTF8, "application/json"),
			};
		});
		this._httpClient = new HttpClient(this._handler, disposeHandler: false);
		var options = new GraphQLHttpClientOptions
		{
			EndPoint = endPoint,
		};
		this.Client = new GraphQLHttpClient(options, serializer, this._httpClient);
	}

	public GraphQLHttpClient Client { get; }

	public JsonElement Variables => this._requestBody!.RootElement.GetProperty("variables");

	public string Query => this._requestBody!.RootElement.GetProperty("query").GetString()!;

	public void Dispose()
	{
		this._requestBody?.Dispose();
		this.Client.Dispose();
		this._httpClient.Dispose();
		this._handler.Dispose();
	}
}
