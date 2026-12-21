// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

using System.ComponentModel.DataAnnotations;

namespace Eventuous.Validation;

/// <summary>
/// Validates commands using .NET Data Annotations attributes (<c>[Required]</c>, <c>[Range]</c>,
/// <c>[StringLength]</c>, <c>[RegularExpression]</c>, etc.) and <see cref="IValidatableObject"/>.
/// Works with any command type — no generic type parameter needed.
/// Register via <c>services.AddSingleton&lt;ICommandValidator, DataAnnotationsValidator&gt;()</c>
/// or the <c>AddDataAnnotationsValidator()</c> extension method.
/// </summary>
public class DataAnnotationsValidator : ICommandValidator {
    private const string UnconditionalSuppressMessage = "Validator.TryValidateObject uses reflection, but this validator is opt-in via DI registration";

    /// <inheritdoc />
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = UnconditionalSuppressMessage)]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = UnconditionalSuppressMessage)]
    public Task<IReadOnlyList<ValidationError>> Validate(object command, CancellationToken cancellationToken) {
        if (command == null) {
            return Task.FromResult<IReadOnlyList<ValidationError>>([new("", "Command cannot be null")]);
        }

        var context = new ValidationContext(command);
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(command, context, results, validateAllProperties: true);

        var errors = results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty).Select(member => new ValidationError(
                member,
                r.ErrorMessage ?? "Validation failed"
            )))
            .ToList();

        return Task.FromResult<IReadOnlyList<ValidationError>>(errors);
    }
}
