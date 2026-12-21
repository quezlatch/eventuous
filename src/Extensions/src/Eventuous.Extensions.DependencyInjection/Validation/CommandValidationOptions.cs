// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

namespace Eventuous;

/// <summary>
/// Configuration options for command validation and error mapping.
/// Configured via <c>AddCommandValidator</c> and <c>AddDataAnnotationsValidator</c> extension methods.
/// </summary>
public class CommandValidationOptions {
    /// <summary>
    /// When <c>true</c>, domain exceptions thrown during command handling map to HTTP 422 Unprocessable Entity
    /// with <c>ProblemDetails</c> instead of the default 400 Bad Request with <c>ValidationProblemDetails</c>.
    /// Command validation exceptions always map to 400 with field-level <c>ValidationProblemDetails</c>.
    /// Defaults to <c>false</c> (legacy behavior).
    /// </summary>
    public bool UseUnprocessableEntityForDomainErrors { get; set; }
}
