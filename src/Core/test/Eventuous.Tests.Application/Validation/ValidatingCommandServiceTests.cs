using Eventuous.Validation;
using Shouldly;

namespace Eventuous.Tests.Application.Validation;

public class ValidatingCommandServiceTests {
    [Test]
    public async Task DelegatesToInnerWhenValidatorPasses() {
        var inner     = new FakeCommandService();
        var validator = new FakeValidator<TestCommand>([]);
        var sut       = new ValidatingCommandService<TestState>(inner, validator);

        var result = await sut.Handle(new TestCommand("ok"), CancellationToken.None);

        result.Success.ShouldBeTrue();
        inner.HandleCallCount.ShouldBe(1);
        validator.ValidateCallCount.ShouldBe(1);
    }

    [Test]
    public async Task ShortCircuitsWhenValidatorFails() {
        var inner     = new FakeCommandService();
        var validator = new FakeValidator<TestCommand>([new("Name", "Required")]);
        var sut       = new ValidatingCommandService<TestState>(inner, validator);

        var result = await sut.Handle(new TestCommand(""), CancellationToken.None);

        result.Success.ShouldBeFalse();
        result.TryGetError(out var error);
        error!.Exception.ShouldBeOfType<CommandValidationException>();
        inner.HandleCallCount.ShouldBe(0);
    }

    [Test]
    public async Task AllErrorsFromValidatorAreReturned() {
        var inner     = new FakeCommandService();
        var validator = new FakeValidator<TestCommand>([new("Name", "Required"), new("Price", "Must be positive")]);
        var sut       = new ValidatingCommandService<TestState>(inner, validator);

        var result = await sut.Handle(new TestCommand(""), CancellationToken.None);

        result.Success.ShouldBeFalse();
        result.TryGetError(out var error);
        var exception = error!.Exception.ShouldBeOfType<CommandValidationException>();
        exception.Errors.Count.ShouldBe(2);
        inner.HandleCallCount.ShouldBe(0);
    }

    [Test]
    public async Task PropagatesCancellationToken() {
        var inner     = new FakeCommandService();
        var validator = new FakeValidator<TestCommand>([]);
        var sut       = new ValidatingCommandService<TestState>(inner, validator);
        using var cts = new CancellationTokenSource();

        await sut.Handle(new TestCommand("ok"), cts.Token);

        validator.LastCancellationToken.ShouldBe(cts.Token);
    }

    [Test]
    public async Task NonMatchingValidatorTypeReturnsNoErrors() {
        var inner     = new FakeCommandService();
        var validator = new FakeValidator<TestCommand>([new("Name", "Required")]);
        var sut       = new ValidatingCommandService<TestState>(inner, validator);

        // Validator is for TestCommand, but we send OtherCommand
        var result = await sut.Handle(new OtherCommand(), CancellationToken.None);

        result.Success.ShouldBeTrue();
        validator.ValidateCallCount.ShouldBe(0);
        inner.HandleCallCount.ShouldBe(1);
    }

    [Test]
    public async Task RawObjectValidatorReceivesCommandAsObject() {
        var inner     = new FakeCommandService();
        var validator = new RawObjectValidator([new("Field", "Error")]);
        var sut       = new ValidatingCommandService<TestState>(inner, validator);

        var result = await sut.Handle(new TestCommand("ok"), CancellationToken.None);

        result.Success.ShouldBeFalse();
        validator.ReceivedCommand.ShouldBeOfType<TestCommand>();
    }

    public record TestCommand(string Name);
    public record OtherCommand;

    public record TestState : State<TestState>;

    class FakeCommandService : ICommandService<TestState> {
        public int HandleCallCount { get; private set; }

        public Task<Result<TestState>> Handle<TCommand>(TCommand command, CancellationToken cancellationToken) where TCommand : class {
            HandleCallCount++;

            return Task.FromResult(Result<TestState>.FromSuccess(new TestState(), [], 0));
        }
    }

    class FakeValidator<TCommand>(IReadOnlyList<ValidationError> errors) : ICommandValidator where TCommand : class {
        public int               ValidateCallCount     { get; private set; }
        public CancellationToken LastCancellationToken { get; private set; }

        public Task<IReadOnlyList<ValidationError>> Validate(object command, CancellationToken cancellationToken) {
            if (command is not TCommand) return Task.FromResult<IReadOnlyList<ValidationError>>([]);

            ValidateCallCount++;
            LastCancellationToken = cancellationToken;

            return Task.FromResult(errors);
        }
    }

    class RawObjectValidator(IReadOnlyList<ValidationError> errors) : ICommandValidator {
        public object? ReceivedCommand { get; private set; }

        public Task<IReadOnlyList<ValidationError>> Validate(object command, CancellationToken cancellationToken) {
            ReceivedCommand = command;

            return Task.FromResult(errors);
        }
    }
}
