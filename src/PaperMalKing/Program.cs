// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Reflection;
using PaperMalKing.Api;
using PaperMalKing.Startup;
using PaperMalKing.Startup.Web;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var isGeneratingOpenApiDocument = string.Equals(
	Assembly.GetEntryAssembly()?.GetName().Name,
	"GetDocument.Insider",
	StringComparison.Ordinal);

#if IsInContainer
var configDir = Environment.GetEnvironmentVariable("TANTEI_CONFIG_DIR") ?? "/config";
#else
var configDir = Environment.GetEnvironmentVariable("TANTEI_CONFIG_DIR");
#endif

if (!string.IsNullOrEmpty(configDir))
{
	foreach (var file in (Span<string>)["appsettings.json", "appsettings.Development.json", "appsettings.Staging.json", "appsettings.Production.json"])
	{
		builder.Configuration.AddJsonFile(System.IO.Path.Join(configDir, file), optional: true);
	}
}

builder.Services.AddWebAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddWebResponseCompression();

builder.Services.AddSingleton<CreditsProvider>();

builder.Services.AddOpenApi(options => options.AddSchemaTransformer<EnumSchemaTransformer>()
											   .AddDocumentTransformer<InternalServerErrorResponseTransformer>());

builder.Host.UseDefaultServiceProvider(c =>
{
	c.ValidateOnBuild = !isGeneratingOpenApiDocument;
	c.ValidateScopes = true;
});

if (!isGeneratingOpenApiDocument)
{
	builder.Host.ConfigureBotServices();
	builder.Host.ConfigureBotHost();
}

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
	app.UseHsts();

	app.UseHttpsRedirection();
}

app.UseResponseCompression();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi().AllowAnonymous();
	app.MapScalarApiReference(x => x.DisableAgent()).AllowAnonymous();
}

app.MapStaticAssets().AllowAnonymous().WithImmutableViteAssets();
app.MapApiEndpoints();

app.Run();
