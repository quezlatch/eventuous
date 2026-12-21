// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

// ReSharper disable CheckNamespace

using Eventuous.Diagnostics;
using Eventuous.Validation;

namespace Microsoft.Extensions.DependencyInjection;

public static partial class ServiceCollectionExtensions {
    /// <param name="services"></param>
    extension(IServiceCollection services) {
        /// <summary>
        /// Registers the application service in the container
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TState"></typeparam>
        /// <returns></returns>
        public IServiceCollection AddCommandService<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T, TState>()
            where T : class, ICommandService<TState>
            where TState : State<TState>, new() {
            services.AddSingleton<T>();

            RegisterCommandService<T, TState>(services);

            return services;
        }

        /// <summary>
        /// Registers the application service in the container
        /// </summary>
        /// <param name="getService">Function to create an app service instance</param>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TState"></typeparam>
        /// <returns></returns>
        public IServiceCollection AddCommandService<T, TState>(Func<IServiceProvider, T> getService)
            where T : class, ICommandService<TState> where TState : State<TState>, new() {
            services.AddSingleton(getService);

            RegisterCommandService<T, TState>(services);

            return services;
        }

        static void RegisterCommandService<T, TState>(IServiceCollection serviceCollection)
            where T : class, ICommandService<TState>
            where TState : State<TState>, new() {
            serviceCollection.AddSingleton(sp => {
                var inner = EventuousDiagnostics.Enabled
                    ? TracedCommandService<TState>.Trace(sp.GetRequiredService<T>())
                    : sp.GetRequiredService<T>();

                var validator = sp.GetService<ICommandValidator>();

                return validator != null
                    ? new ValidatingCommandService<TState>(inner, validator)
                    : inner;
            });
        }
    }
}
