
using FluentValidation;

namespace Masar.Application.Features.TrainLiveLocations.Commands.UpdateTrainLiveLocation;

public sealed class UpdateTrainLiveLocationCommandValidator
    : AbstractValidator<UpdateTrainLiveLocationCommand>
{
    public UpdateTrainLiveLocationCommandValidator()
    {
        RuleFor(x => x.TripId)
            .NotEmpty();

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90m, 90m);

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180m, 180m);

        RuleFor(x => x.SpeedKmh)
            .InclusiveBetween(0m, 999m);

        RuleFor(x => x.DelayMinutes)
            .GreaterThanOrEqualTo(0);
    }
}
