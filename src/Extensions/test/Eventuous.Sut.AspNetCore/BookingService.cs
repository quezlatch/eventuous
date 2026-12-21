using Eventuous.Extensions.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using Eventuous.Sut.App;
using Eventuous.Sut.Domain;
using NodaTime;

namespace Eventuous.Sut.AspNetCore;

using static SutBookingCommands;

public class BookingService : CommandService<Booking, BookingState, BookingId> {
    public BookingService(IEventStore store, ILogger<BookingService> log, StreamNameMap? streamNameMap = null)
        : base(store, streamNameMap: streamNameMap) {
        log.LogInformation("Instantiating Booking service");

        On<BookRoom>()
            .InState(ExpectedState.New)
            .GetId(cmd => new(cmd.BookingId))
            .Act((booking, cmd) => booking.BookRoom(cmd.RoomId, new(cmd.CheckIn, cmd.CheckOut), new(cmd.Price), cmd.GuestId));

        On<NestedCommands.NestedBookRoom>()
            .InState(ExpectedState.New)
            .GetId(cmd => new(cmd.BookingId))
            .Act((booking, cmd) => booking.BookRoom(cmd.RoomId, new(cmd.CheckIn, cmd.CheckOut), new(cmd.Price), cmd.GuestId));

        On<Commands.RecordPayment>()
            .InState(ExpectedState.Existing)
            .GetId(cmd => cmd.BookingId)
            .Act((booking, cmd) => booking.RecordPayment(cmd.PaymentId, cmd.Amount, cmd.PaidAt));

        On<ImportBooking>()
            .InState(ExpectedState.New)
            .GetId(cmd => cmd.BookingId)
            .Act((booking, cmd) => booking.Import(cmd.RoomId, cmd.Period, cmd.Price));

        On<FailWithDomainError>()
            .InState(ExpectedState.Any)
            .GetId(cmd => new BookingId(cmd.BookingId))
            .Act((_, cmd) => throw new DomainException(cmd.ErrorMessage));
    }
}

public static class SutBookingCommands {
    public const string BookRoute       = "book";
    public const string NestedBookRoute = "nested-book";

    [HttpCommand(Route = BookRoute)]
    public record BookRoom(
            [property: Required] [property: StringLength(50, MinimumLength = 1)] string BookingId,
            [property: Required] string RoomId,
            LocalDate CheckIn,
            LocalDate CheckOut,
            [property: Range(0.01, double.MaxValue, ErrorMessage = "Price must be positive")] float Price,
            string?   GuestId
        );

    public record ImportBooking(BookingId BookingId, string RoomId, StayPeriod Period, Money Price);

    public const string FailRoute = "fail";

    [HttpCommand(Route = FailRoute)]
    public record FailWithDomainError(string BookingId, string ErrorMessage);

    [HttpCommands<BookingState>]
    public static class NestedCommands {
        [HttpCommand(Route = NestedBookRoute)]
        public record NestedBookRoom(
                [property: Required] [property: StringLength(50, MinimumLength = 1)] string BookingId,
                [property: Required] string RoomId,
                LocalDate CheckIn,
                LocalDate CheckOut,
                [property: Range(0.01, double.MaxValue, ErrorMessage = "Price must be positive")] float Price,
                string?   GuestId
            );
    }
}
