// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

namespace Eventuous.Validation;

/// <summary>
/// Exception thrown when command validation fails. Carries the list of validation errors.
/// Derives from <see cref="DomainException"/> so the HTTP layer maps it to a 400 Bad Request
/// with a <c>ValidationProblemDetails</c> response.
/// </summary>
public class CommandValidationException : DomainException {
    /// <summary>
    /// Creates a new command validation exception with the given validation errors.
    /// </summary>
    /// <param name="errors">Validation errors collected from all validators</param>
    public CommandValidationException(IReadOnlyList<ValidationError> errors)
        : base("Command validation failed") => Errors = errors;

    /// <summary>
    /// Validation errors collected from all validators that ran for the command.
    /// </summary>
    public IReadOnlyList<ValidationError> Errors { get; }
}
