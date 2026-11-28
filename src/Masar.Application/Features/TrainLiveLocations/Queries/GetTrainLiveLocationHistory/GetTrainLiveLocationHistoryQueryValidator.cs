using FluentValidation;

namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetTrainLiveLocationHistory;

public sealed class GetTrainLiveLocationHistoryQueryValidator
    : AbstractValidator<GetTrainLiveLocationHistoryQuery>
{
    public GetTrainLiveLocationHistoryQueryValidator()
    {
        RuleFor(x => x.TripId)
            .NotEmpty();

        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.FromDate)
            .LessThanOrEqualTo(x => x.ToDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate must be earlier than or equal to ToDate.");
    }
}