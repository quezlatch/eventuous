// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

namespace Eventuous.Validation;

/// <summary>
/// Validates a command before it is handled by the command service.
/// Implementations are resolved from the dependency injection container and run for every command.
/// Validators that do not apply to a given command type should return an empty error list.
/// Use pattern matching (<c>if (command is not MyCommand cmd) return []</c>) for type-safe access.
/// </summary>
public interface ICommandValidator {
    /// <summary>
    /// Validates the given command and returns a list of validation errors.
    /// An empty list indicates the command is valid (or the validator does not apply to this command type).
    /// </summary>
    /// <param name="command">Command instance to validate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of validation errors, or an empty list if the command is valid</returns>
    Task<IReadOnlyList<ValidationError>> Validate(object command, CancellationToken cancellationToken);
}
