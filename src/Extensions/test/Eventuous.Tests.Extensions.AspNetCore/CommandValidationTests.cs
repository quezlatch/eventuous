using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using static Eventuous.Sut.AspNetCore.SutBookingCommands;

namespace Eventuous.Tests.Extensions.AspNetCore;

using Fixture;

[ClassDataSource<WebApplicationFactory<Program>>]
public class CommandValidationTests(WebApplicationFactory<Program> factory) : TestBaseWithLogs {
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Test]
    public async Task ValidCommandReturns200() {
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var cmd      = ServerFixture.GetBookRoom();
        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task InvalidCommandReturns400WithFieldLevelErrors() {
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        // Negative price triggers [Range] validation error
        var cmd = new BookRoom(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), date, date.PlusDays(1), -50, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("Price");
        problem.Errors["Price"].ShouldContain("Price must be positive");
    }

    [Test]
    public async Task MultipleFieldErrorsAreAllPresentInResponse() {
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        // Empty BookingId and negative Price
        var cmd = new BookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), -50, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("BookingId");
        problem.Errors.ShouldContainKey("Price");
    }

    [Test]
    public async Task EmptyBookingIdReturns400() {
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new BookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), 100, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("BookingId");
    }

    [Test]
    public async Task ValidationProblemHasCorrectContentType() {
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new BookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), 100, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.ContentType.ShouldNotBeNull();
        response.ContentType.ShouldContain("application/problem+json");
    }

    [Test]
    public async Task ValidationProblemHasCorrectStatusAndTitle() {
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new BookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), 100, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(400);
        problem.Title.ShouldBe("Command validation failed");
    }

    [Test]
    public async Task NestedCommandValidReturns200() {
        var fixture = CreateFixtureWithNestedRoute();
        using var client = fixture.GetClient();

        var cmd      = ServerFixture.GetNestedBookRoom(new DateTime(2023, 10, 1));
        var request  = new RestRequest(NestedBookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task NestedCommandEmptyBookingIdReturns400() {
        var fixture = CreateFixtureWithNestedRoute();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new NestedCommands.NestedBookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), 100, "guest");

        var request  = new RestRequest(NestedBookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("BookingId");
    }

    [Test]
    public async Task NestedCommandNegativePriceReturns400() {
        var fixture = CreateFixtureWithNestedRoute();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new NestedCommands.NestedBookRoom(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), date, date.PlusDays(1), -50, "guest");

        var request  = new RestRequest(NestedBookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("Price");
        problem.Errors["Price"].ShouldContain("Price must be positive");
    }

    [Test]
    public async Task NestedCommandMultipleViolationsReturnAllErrors() {
        var fixture = CreateFixtureWithNestedRoute();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        // Empty BookingId and negative Price
        var cmd = new NestedCommands.NestedBookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), -50, "guest");

        var request  = new RestRequest(NestedBookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("BookingId");
        problem.Errors.ShouldContainKey("Price");
    }

    [Test]
    public async Task DomainExceptionReturns400ByDefault() {
        // Default behavior: DomainException → 400 with ValidationProblemDetails (legacy)
        var fixture = CreateFixtureWithFailRoute();
        using var client = fixture.GetClient();

        var cmd = new FailWithDomainError(Guid.NewGuid().ToString(), "Booking is already cancelled");

        var request  = new RestRequest(FailRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(400);
    }

    [Test]
    public async Task DomainExceptionReturns422WhenOptedIn() {
        var fixture = CreateFixtureWithFailRouteOptIn();
        using var client = fixture.GetClient();

        var cmd = new FailWithDomainError(Guid.NewGuid().ToString(), "Booking is already cancelled");

        var request  = new RestRequest(FailRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task DomainExceptionReturnsProblemDetailsNotValidationProblemWhenOptedIn() {
        var fixture = CreateFixtureWithFailRouteOptIn();
        using var client = fixture.GetClient();

        var cmd = new FailWithDomainError(Guid.NewGuid().ToString(), "Booking is already cancelled");

        var request  = new RestRequest(FailRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // DomainException should produce ProblemDetails, not ValidationProblemDetails
        var problem = JsonSerializer.Deserialize<ProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(422);
        problem.Title.ShouldNotBeNullOrEmpty();

        // Should NOT have field-level errors (that's for validation problems)
        response.Content.ShouldNotContain("\"errors\"");
    }

    [Test]
    public async Task DomainExceptionContentTypeIsProblemJsonWhenOptedIn() {
        var fixture = CreateFixtureWithFailRouteOptIn();
        using var client = fixture.GetClient();

        var cmd = new FailWithDomainError(Guid.NewGuid().ToString(), "Some domain error");

        var request  = new RestRequest(FailRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.ContentType.ShouldNotBeNull();
        response.ContentType.ShouldContain("application/problem+json");
    }

    [Test]
    public async Task ValidationErrorStillReturns400() {
        // Validation errors always return 400, regardless of the domain error option
        var fixture = CreateFixture();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new BookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), 100, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(400);
        problem.Errors.ShouldContainKey("BookingId");
    }

    [Test]
    public async Task ValidationErrorReturns400WhenOptedIn() {
        // Even with 422 opt-in, validation errors still return 400
        var fixture = CreateFixtureWithOptIn();
        using var client = fixture.GetClient();

        var now  = new DateTime(2023, 10, 1);
        var date = LocalDate.FromDateTime(now);

        var cmd = new BookRoom("", Guid.NewGuid().ToString(), date, date.PlusDays(1), 100, "guest");

        var request  = new RestRequest(BookRoute).AddJsonBody(cmd);
        var response = await client.ExecutePostAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(response.Content!, JsonOptions);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(400);
        problem.Errors.ShouldContainKey("BookingId");
    }

    ServerFixture CreateFixture()
        => new(
            factory,
            _ => { },
            app => app.MapCommands<BookingState>().MapCommand<BookRoom>()
        );

    ServerFixture CreateFixtureWithOptIn()
        => new(
            factory,
            services => services.AddDataAnnotationsCommandValidator(useUnprocessableEntityForDomainErrors: true),
            app => app.MapCommands<BookingState>().MapCommand<BookRoom>()
        );

    ServerFixture CreateFixtureWithNestedRoute()
        => new(
            factory,
            _ => { },
            app => app.MapCommands<BookingState>()
                .MapCommand<BookRoom>()
                .MapCommand<NestedCommands.NestedBookRoom>()
        );

    ServerFixture CreateFixtureWithFailRoute()
        => new(
            factory,
            _ => { },
            app => app.MapCommands<BookingState>()
                .MapCommand<FailWithDomainError>()
        );

    ServerFixture CreateFixtureWithFailRouteOptIn()
        => new(
            factory,
            services => services.AddDataAnnotationsCommandValidator(useUnprocessableEntityForDomainErrors: true),
            app => app.MapCommands<BookingState>()
                .MapCommand<FailWithDomainError>()
        );
}
