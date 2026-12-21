// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

namespace Eventuous.Validation;

/// <summary>
/// Command service decorator that validates commands before delegating to the inner service.
/// The validator is received via constructor injection and is always present — the decorator
/// is only instantiated when a validator is registered in DI.
/// </summary>
/// <param name="inner">The inner command service to delegate to</param>
/// <param name="validator">The validator to run for every command</param>
/// <typeparam name="TState">State type</typeparam>
public class ValidatingCommandService<TState>(ICommandService<TState> inner, ICommandValidator validator) : ICommandService<TState>
    where TState : State<TState>, new() {
    public async Task<Result<TState>> Handle<TCommand>(TCommand command, CancellationToken cancellationToken) where TCommand : class {
        var errors = await validator.Validate(command, cancellationToken).NoContext();

        if (errors.Count > 0) {
            return Result<TState>.FromError(new CommandValidationException(errors));
        }

        return await inner.Handle(command, cancellationToken).NoContext();
    }
}
