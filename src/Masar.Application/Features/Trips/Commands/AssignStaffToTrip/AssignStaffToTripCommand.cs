using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Commands.AssignStaffToTrip;

public sealed record AssignStaffToTripCommand : IRequest<Result<Updated>>
{
    public Guid TripId { get; init; }
    public Guid StaffUserId { get; init; }
}