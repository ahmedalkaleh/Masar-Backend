using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Commands.UnassignStaffFromTrip;

public sealed record UnassignStaffFromTripCommand : IRequest<Result<Updated>>
{
    public Guid TripId { get; init; }
    public Guid StaffUserId { get; init; }
}
