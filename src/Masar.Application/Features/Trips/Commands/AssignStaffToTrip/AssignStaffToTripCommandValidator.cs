using FluentValidation;

namespace Masar.Application.Features.Trips.Commands.AssignStaffToTrip;

public sealed class AssignStaffToTripCommandValidator : AbstractValidator<AssignStaffToTripCommand>
{
    public AssignStaffToTripCommandValidator()
    {
        RuleFor(x => x.TripId)
            .NotEmpty().WithMessage("TripId is required.");

        RuleFor(x => x.StaffUserId)
            .NotEmpty().WithMessage("StaffUserId is required.");
    }
}