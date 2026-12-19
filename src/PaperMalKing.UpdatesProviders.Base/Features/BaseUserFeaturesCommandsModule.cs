// SPDX-License-Identifier: AGPL-3.0-or-later
// Copyright (C) 2021-2026 N0D4N

using System.Diagnostics.CodeAnalysis;
using Humanizer;
using Microsoft.Extensions.Logging;
using NetCord;
using PaperMalKing.Common;
using PaperMalKing.Database.Models;

namespace PaperMalKing.UpdatesProviders.Base.Features;

public abstract class BaseUserFeaturesCommandsModule<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TUser,
													 [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] TFeature>(
	BaseUserFeaturesService<TUser, TFeature> userFeaturesService,
	ILogger<BaseUserFeaturesCommandsModule<TUser, TFeature>> logger,
	InteractionResponseState responseState) : BotCommandsModule(responseState)
	where TUser : class, IUpdateProviderUser<TFeature>
	where TFeature : unmanaged, Enum, IComparable, IConvertible, IFormattable
{
	protected override bool IsResponseVisibleOnlyForRequester => true;

	public virtual async Task EnableFeatureCommand(string unparsedFeature)
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);
		var feature = FeaturesHelper<TFeature>.Parse(unparsedFeature);
		var displayName = (this.Context.User as GuildUser)?.Nickname ?? this.Context.User.GlobalName ?? this.Context.User.Username;

		logger.TryingToEnableFeature(feature, displayName);
		try
		{
			await userFeaturesService.EnableFeaturesAsync(feature, this.Context.User.Id);
		}
		catch (Exception ex)
		{
			logger.FailedToEnableFeature(ex, feature, displayName);
			throw;
		}

		logger.SuccessfullyEnabledFeature(feature, displayName);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully enabled {feature.Humanize()} for you"));
	}

	public virtual async Task DisableFeatureCommand(string unparsedFeature)
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);
		var feature = FeaturesHelper<TFeature>.Parse(unparsedFeature);
		var displayName = (this.Context.User as GuildUser)?.Nickname ?? this.Context.User.GlobalName ?? this.Context.User.Username;

		logger.TryingToDisableFeature(feature, displayName);
		try
		{
			await userFeaturesService.DisableFeaturesAsync(feature, this.Context.User.Id);
		}
		catch (Exception ex)
		{
			logger.FailedToDisableFeature(ex, feature, displayName);
			throw;
		}

		logger.SuccessfullyDisabledFeature(feature, displayName);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed($"Successfully disabled {feature.Humanize()} for you"));
	}

	public virtual async Task ListFeaturesCommand()
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);

		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed("All features")
			.WithDescription(FeaturesHelper<TFeature>.Features
				.Select(x => $"[{x.Description}] - {x.Summary}").JoinToString(";\n")));
	}

	public virtual async Task EnabledFeaturesCommand()
	{
		await this.DeferAsync();
		using var scope = CreateLoggerScope(logger, this.Context);

		var featuresDesc = userFeaturesService.EnabledFeatures(this.Context.User.Id);
		await this.EditResponseAsync(EmbedTemplate.SuccessEmbed("Your enabled features").WithDescription(featuresDesc));
	}
}
