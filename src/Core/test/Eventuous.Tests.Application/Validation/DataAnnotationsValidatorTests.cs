using System.ComponentModel.DataAnnotations;
using Eventuous.Validation;
using Shouldly;

namespace Eventuous.Tests.Application.Validation;

public class DataAnnotationsValidatorTests {
    readonly DataAnnotationsValidator _validator = new();

    [Test]
    public async Task ValidObjectReturnsNoErrors() {
        var command = new ValidCommand("hello", 50);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.ShouldBeEmpty();
    }

    [Test]
    public async Task RequiredFieldMissingReturnsError() {
        var command = new ValidCommand(null!, 50);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(1);
        errors[0].Field.ShouldBe("Name");
        errors[0].Message.ShouldNotBeNullOrEmpty();
    }

    [Test]
    public async Task RangeViolationReturnsError() {
        var command = new ValidCommand("hello", 200);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(1);
        errors[0].Field.ShouldBe("Amount");
    }

    [Test]
    public async Task StringLengthViolationReturnsError() {
        var command = new ValidCommand("this name is way too long for the limit", 50);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(1);
        errors[0].Field.ShouldBe("Name");
    }

    [Test]
    public async Task MultipleViolationsReturnMultipleErrors() {
        var command = new ValidCommand(null!, 200);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(2);
        errors.ShouldContain(e => e.Field == "Name");
        errors.ShouldContain(e => e.Field == "Amount");
    }

    [Test]
    public async Task CustomErrorMessageIsUsed() {
        var command = new ValidCommand("hello", -1);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(1);
        errors[0].Message.ShouldBe("Amount must be positive");
    }

    [Test]
    public async Task NullCommandReturnsError() {
        var errors = await _validator.Validate(null!, CancellationToken.None);

        errors.Count.ShouldBe(1);
    }

    [Test]
    public async Task ObjectWithoutAnnotationsReturnsNoErrors() {
        var command = new object();

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.ShouldBeEmpty();
    }

    [Test]
    public async Task IValidatableObjectIsInvoked() {
        var command = new ValidatableCommand("hello", 50, "mismatch");

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.ShouldContain(e => e.Message == "Passwords do not match");
    }

    [Test]
    public async Task WorksWithAnyCommandType() {
        // The same validator instance works with different command types
        var cmd1 = new ValidCommand(null!, 50);
        var cmd2 = new AnotherCommand(-5);

        var errors1 = await _validator.Validate(cmd1, CancellationToken.None);
        var errors2 = await _validator.Validate(cmd2, CancellationToken.None);

        errors1.ShouldNotBeEmpty();
        errors2.ShouldNotBeEmpty();
        errors1[0].Field.ShouldBe("Name");
        errors2[0].Field.ShouldBe("Value");
    }

    [Test]
    public async Task MultiMemberNameResultProducesErrorPerMember() {
        // A ValidationResult with multiple member names should produce one ValidationError per member
        var command = new MultiMemberCommand("hello", "world");

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(2);
        errors.ShouldContain(e => e.Field == "Field1" && e.Message == "Fields must match");
        errors.ShouldContain(e => e.Field == "Field2" && e.Message == "Fields must match");
    }

    [Test]
    public async Task EmptyMemberNamesProducesSingleErrorWithEmptyField() {
        // Object-level validation (no member names) should produce one error with empty field
        var command = new ObjectLevelCommand(-1);

        var errors = await _validator.Validate(command, CancellationToken.None);

        errors.Count.ShouldBe(1);
        errors[0].Field.ShouldBe("");
        errors[0].Message.ShouldBe("Object is invalid");
    }

    public record ValidCommand(
        [property: Required] [property: StringLength(10, MinimumLength = 1)] string Name,
        [property: Range(0, 100, ErrorMessage = "Amount must be positive")] int Amount
    );

    public record AnotherCommand(
        [property: Range(0, int.MaxValue)] int Value
    );

    public record ValidatableCommand(string Name, int Amount, string Confirm) : IValidatableObject {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) {
            if (Name != Confirm) {
                yield return new("Passwords do not match", [nameof(Confirm)]);
            }
        }
    }

    public record MultiMemberCommand(string Field1, string Field2) : IValidatableObject {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) {
            if (Field1 != Field2) {
                yield return new("Fields must match", [nameof(Field1), nameof(Field2)]);
            }
        }
    }

    public record ObjectLevelCommand(int Value) : IValidatableObject {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) {
            if (Value < 0) {
                yield return new("Object is invalid"); // no member names
            }
        }
    }
}
