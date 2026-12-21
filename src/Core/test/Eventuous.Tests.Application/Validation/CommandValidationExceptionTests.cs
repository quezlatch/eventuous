using Eventuous.Validation;
using Shouldly;

namespace Eventuous.Tests.Application.Validation;

public class CommandValidationExceptionTests {
    [Test]
    public void CarriesAllErrors() {
        var errors = new List<ValidationError> {
            new("Name", "Required"),
            new("Price", "Must be positive"),
            new("Price", "Must be less than 10000")
        };

        var exception = new CommandValidationException(errors);

        exception.Errors.Count.ShouldBe(3);
        exception.Errors[0].ShouldBe(new ValidationError("Name", "Required"));
        exception.Errors[1].ShouldBe(new ValidationError("Price", "Must be positive"));
        exception.Errors[2].ShouldBe(new ValidationError("Price", "Must be less than 10000"));
    }

    [Test]
    public void DerivesFromDomainException() {
        var exception = new CommandValidationException([]);

        exception.ShouldBeAssignableTo<DomainException>();
    }

    [Test]
    public void HasDefaultMessage() {
        var exception = new CommandValidationException([]);

        exception.Message.ShouldBe("Command validation failed");
    }

    [Test]
    public void EmptyErrorsListIsValid() {
        var exception = new CommandValidationException([]);

        exception.Errors.ShouldBeEmpty();
    }
}
