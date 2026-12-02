using FluentValidation;

namespace Masar.Application.Features.Trips.Commands.UnassignStaffFromTrip;

public sealed class UnassignStaffFromTripCommandValidator : AbstractValidator<UnassignStaffFromTripCommand>
{
    public UnassignStaffFromTripCommandValidator()
    {
        RuleFor(x => x.TripId)
            .NotEmpty().WithMessage("TripId is required.");

        RuleFor(x => x.StaffUserId)
            .NotEmpty().WithMessage("StaffUserId is required.");
    }
}