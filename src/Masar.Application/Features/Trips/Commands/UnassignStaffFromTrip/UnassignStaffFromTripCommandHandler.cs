using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.UnassignStaffFromTrip;

public sealed class UnassignStaffFromTripCommandHandler(
    ILogger<UnassignStaffFromTripCommandHandler> logger,
    IAppDbContext context) : IRequestHandler<UnassignStaffFromTripCommand, Result<Updated>>
{
    private readonly ILogger<UnassignStaffFromTripCommandHandler> _logger = logger;
    private readonly IAppDbContext _context = context;

    public async Task<Result<Updated>> Handle(UnassignStaffFromTripCommand request, CancellationToken ct)
    {
        var trip = await _context.Trips
            .Include(t => t.StaffAssignments)
            .FirstOrDefaultAsync(t => t.Id == request.TripId && !t.IsDelete, ct);

        if (trip is null)
        {
            _logger.LogWarning("Unassign staff aborted: Trip '{TripId}' not found.", request.TripId);
            return TripErrors.TripNotFound;
        }

        var unassignResult = trip.UnassignStaff(request.StaffUserId);
        if (unassignResult.IsError)
            return unassignResult.Errors;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Staff '{StaffUserId}' unassigned from Trip '{TripId}'.",
            request.StaffUserId,
            request.TripId);

        return Result.Updated;
    }
}