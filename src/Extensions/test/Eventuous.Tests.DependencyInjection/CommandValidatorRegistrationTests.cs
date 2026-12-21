using Eventuous.Tests.DependencyInjection.Sut;
using Eventuous.Validation;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TestState = Eventuous.Tests.DependencyInjection.Sut.TestState;

namespace Eventuous.Tests.DependencyInjection;

public class CommandValidatorRegistrationTests {
    [Test]
    public void ValidatorIsRegisteredAndResolved() {
        var services = new ServiceCollection();
        services.AddCommandValidator<TestCommandValidator>();

        var sp       = services.BuildServiceProvider();
        var resolved = sp.GetService<ICommandValidator>();

        resolved.ShouldNotBeNull();
        resolved.ShouldBeOfType<TestCommandValidator>();
    }

    [Test]
    public void DataAnnotationsValidatorIsRegisteredAsSingleton() {
        var services = new ServiceCollection();
        services.AddDataAnnotationsCommandValidator();

        var sp        = services.BuildServiceProvider();
        var resolved1 = sp.GetService<ICommandValidator>();
        var resolved2 = sp.GetService<ICommandValidator>();

        resolved1.ShouldBeOfType<DataAnnotationsValidator>();
        resolved1.ShouldBeSameAs(resolved2); // singleton
    }

    [Test]
    public void ServiceIsWrappedWithValidatingDecoratorWhenValidatorExists() {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore, FakeStore>();
        services.AddCommandValidator<TestCommandValidator>();
        services.AddCommandService<TestCommandService, TestState>();

        var sp      = services.BuildServiceProvider();
        var service = sp.GetRequiredService<ICommandService<TestState>>();

        service.ShouldBeOfType<ValidatingCommandService<TestState>>();
    }

    [Test]
    public void ServiceIsNotWrappedWithValidatorWhenNoValidatorExists() {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore, FakeStore>();
        services.AddCommandService<TestCommandService, TestState>();

        var sp      = services.BuildServiceProvider();
        var service = sp.GetRequiredService<ICommandService<TestState>>();

        service.ShouldNotBeOfType<ValidatingCommandService<TestState>>();
    }

    [Test]
    public async Task ValidationShortCircuitsWhenValidatorFails() {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore, FakeStore>();
        services.AddCommandValidator<FailingTestCommandValidator>();
        services.AddCommandService<TestCommandService, TestState>();

        var sp      = services.BuildServiceProvider();
        var service = sp.GetRequiredService<ICommandService<TestState>>();

        var result = await service.Handle(new TestCommand(""), CancellationToken.None);

        result.Success.ShouldBeFalse();
        result.TryGetError(out var error);
        error!.Exception.ShouldBeOfType<CommandValidationException>();
    }

    [Test]
    public async Task ValidationPassesThroughWhenValidatorSucceeds() {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore, FakeStore>();
        services.AddCommandValidator<TestCommandValidator>();
        services.AddCommandService<TestCommandService, TestState>();

        var sp      = services.BuildServiceProvider();
        var service = sp.GetRequiredService<ICommandService<TestState>>();

        // TestCommandValidator only fails on empty name, so "ok" should pass through
        // The inner service will fail because FakeStore doesn't implement anything,
        // but the key assertion is that it's NOT a CommandValidationException
        var result = await service.Handle(new TestCommand("ok"), CancellationToken.None);

        if (!result.Success) {
            result.TryGetError(out var error);
            error!.Exception.ShouldNotBeOfType<CommandValidationException>();
        }
    }

    public record TestCommand(string Name);

    public class TestCommandValidator : ICommandValidator {
        public Task<IReadOnlyList<ValidationError>> Validate(object command, CancellationToken cancellationToken) {
            if (command is not TestCommand cmd) return Task.FromResult<IReadOnlyList<ValidationError>>([]);

            IReadOnlyList<ValidationError> errors = string.IsNullOrEmpty(cmd.Name)
                ? [new("Name", "Required")]
                : [];

            return Task.FromResult(errors);
        }
    }

    public class FailingTestCommandValidator : ICommandValidator {
        public Task<IReadOnlyList<ValidationError>> Validate(object command, CancellationToken cancellationToken) {
            if (command is not TestCommand) return Task.FromResult<IReadOnlyList<ValidationError>>([]);

            return Task.FromResult<IReadOnlyList<ValidationError>>([new("Name", "Always fails")]);
        }
    }

    public class TestCommandService(IEventStore store) : CommandService<TestState>(store);
}
