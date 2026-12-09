// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace PaperMalKing.Api;

internal sealed class InternalServerErrorResponseTransformer : IOpenApiDocumentTransformer
{
	private const string ResponseId = "InternalServerError";

	private const string ProblemDetailsSchemaId = nameof(ProblemDetails);

	private const string StatusCode = "500";

	public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
	{
		var problemDetailsSchema = await context.GetOrCreateSchemaAsync(typeof(ProblemDetails), parameterDescription: null, cancellationToken)
												.ConfigureAwait(false);
		document.AddComponent(ProblemDetailsSchemaId, problemDetailsSchema);
		document.AddComponent<IOpenApiResponse>(ResponseId, new OpenApiResponse
		{
			Description = "Internal Server Error",
			Content = new Dictionary<string, IOpenApiMediaType>(StringComparer.Ordinal)
			{
				["application/problem+json"] = new OpenApiMediaType { Schema = new OpenApiSchemaReference(ProblemDetailsSchemaId, document) },
			},
		});

		foreach (var operation in document.Paths.Values.SelectMany(static path => path.Operations?.Values.AsEnumerable() ?? []))
		{
			operation.Responses ??= [];
			operation.Responses.TryAdd(StatusCode, new OpenApiResponseReference(ResponseId, document));
		}
	}
}
