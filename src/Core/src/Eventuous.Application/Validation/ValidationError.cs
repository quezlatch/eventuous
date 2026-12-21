// Copyright (C) Eventuous HQ OÜ. All rights reserved
// Licensed under the Apache License, Version 2.0.

namespace Eventuous.Validation;

/// <summary>
/// Represents a single command validation error, identifying the field that failed validation
/// and a human-readable message describing the failure.
/// </summary>
/// <param name="Field">Name of the command field that failed validation</param>
/// <param name="Message">Human-readable description of the validation failure</param>
public record ValidationError(string Field, string Message);
