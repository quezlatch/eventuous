// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

// ReSharper disable CheckNamespace

using Eventuous.Validation;

namespace Microsoft.Extensions.DependencyInjection;

public static partial class ServiceCollectionExtensions {
    /// <param name="services"></param>
    extension(IServiceCollection services) {
        /// <summary>
        /// Registers a command validator in the container. The validator will be resolved and executed
        /// for every command handled by a command service that is wrapped with
        /// <see cref="ValidatingCommandService{TState}"/>.
        /// </summary>
        /// <param name="useUnprocessableEntityForDomainErrors">
        /// When <c>true</c>, domain exceptions thrown during command handling map to HTTP 422 Unprocessable Entity
        /// instead of the default 400 Bad Request. Command validation exceptions always map to 400.
        /// </param>
        /// <typeparam name="TValidator">Validator implementation type</typeparam>
        /// <returns></returns>
        public IServiceCollection AddCommandValidator<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TValidator>(
                bool useUnprocessableEntityForDomainErrors = false
            )
            where TValidator : class, ICommandValidator {
            services.AddTransient<ICommandValidator, TValidator>();
            services.Configure<CommandValidationOptions>(o => o.UseUnprocessableEntityForDomainErrors = useUnprocessableEntityForDomainErrors);

            return services;
        }

        /// <summary>
        /// Registers the <see cref="DataAnnotationsValidator"/> in the container. This validator uses
        /// .NET Data Annotations attributes (<c>[Required]</c>, <c>[Range]</c>, <c>[StringLength]</c>, etc.)
        /// and <c>IValidatableObject</c> to validate any command type. Register this before
        /// <c>AddCommandService</c> so the command service is wrapped with validation.
        /// </summary>
        /// <param name="useUnprocessableEntityForDomainErrors">
        /// When <c>true</c>, domain exceptions thrown during command handling map to HTTP 422 Unprocessable Entity
        /// instead of the default 400 Bad Request. Command validation exceptions always map to 400.
        /// </param>
        /// <returns></returns>
        public IServiceCollection AddDataAnnotationsCommandValidator(bool useUnprocessableEntityForDomainErrors = false) {
            services.AddSingleton<ICommandValidator, DataAnnotationsValidator>();
            services.Configure<CommandValidationOptions>(o => o.UseUnprocessableEntityForDomainErrors = useUnprocessableEntityForDomainErrors);

            return services;
        }
    }
}
