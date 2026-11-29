using FluentValidation;

namespace Masar.Application.Features.Carriages.Commands.CreateCarriageWithSeats;

public sealed class CreateCarriageWithSeatsCommandValidator
    : AbstractValidator<CreateCarriageWithSeatsCommand>
{
    public CreateCarriageWithSeatsCommandValidator()
    {
        RuleFor(x => x.TrainId)
            .NotEmpty();

        RuleFor(x => x.CarriageNumber)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Seats)
            .NotNull();

        RuleFor(x => x.Seats)
            .Must(seats => seats == null || seats.Count <= 500)
            .WithMessage("A carriage cannot contain more than 500 seats.");

        RuleForEach(x => x.Seats)
            .SetValidator(new SeatInCarriageValidator());

        RuleFor(x => x.Seats)
            .Must(seats => seats == null ||
                seats.Select(s => (
                    Row: s.RowNumber?.Trim(),
                    s.ColumnNumber
                )).Distinct().Count() == seats.Count)
            .WithMessage("Seat positions must be unique within a carriage.");
    }

    private sealed class SeatInCarriageValidator
        : AbstractValidator<CreateCarriageWithSeatsCommand.CreateSeatInCarriageCommand>
    {
        public SeatInCarriageValidator()
        {
            RuleFor(x => x.RowNumber)
                .NotEmpty()
                .MaximumLength(2);

            RuleFor(x => x.ColumnNumber)
                .InclusiveBetween((byte)1, (byte)6);

            RuleFor(x => x.SeatType)
                .IsInEnum();
        }
    }
}