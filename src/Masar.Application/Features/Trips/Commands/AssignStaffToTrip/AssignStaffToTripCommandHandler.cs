using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Identity;
using Masar.Domain.Trips;
using Masar.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.AssignStaffToTrip;

public sealed class AssignStaffToTripCommandHandler(
    ILogger<AssignStaffToTripCommandHandler> logger,
    IAppDbContext context) : IRequestHandler<AssignStaffToTripCommand, Result<Updated>>
{
    private readonly ILogger<AssignStaffToTripCommandHandler> _logger = logger;
    private readonly IAppDbContext _context = context;

    public async Task<Result<Updated>> Handle(AssignStaffToTripCommand request, CancellationToken ct)
    {
        var trip = await _context.Trips
            .Include(t => t.StaffAssignments)
            .FirstOrDefaultAsync(t => t.Id == request.TripId && !t.IsDelete, ct);

        if (trip is null)
        {
            _logger.LogWarning("Assign staff aborted: Trip '{TripId}' not found.", request.TripId);
            return TripErrors.TripNotFound;
        }

        if (trip.Status is TripStatus.Completed or TripStatus.Cancelled)
        {
            _logger.LogWarning(
                "Assign staff aborted: Trip '{TripId}' has status '{Status}'.",
                request.TripId,
                trip.Status);

            return Error.Conflict(
                "Trip.InvalidStatus",
                "Cannot assign staff to a completed or cancelled trip.");
        }

        var staffUser = await _context.Users
            .AsNoTracking()
            .Include(x => x.StaffAssignments.Where(a =>
                a.IsActive &&
                (a.Trip.Status == TripStatus.Scheduled ||
                 a.Trip.Status == TripStatus.OnTheWay)))
                .ThenInclude(a => a.Trip)
            .FirstOrDefaultAsync(
                u => u.Id == request.StaffUserId && !u.IsDelete,
                ct);

        if (staffUser is null)
        {
            _logger.LogWarning("Assign staff aborted: User '{StaffUserId}' not found.", request.StaffUserId);
            return Error.NotFound("User.NotFound", "User was not found.");
        }

        // تأكد من تطابق اسم الـ Enum للدور في مشروعك (مثلاً Role.Staff أو UserRole.Staff)
        if (staffUser.Role != Role.Staff)
        {
            _logger.LogWarning(
                "Assign staff aborted: User '{StaffUserId}' does not have Staff role (current: '{Role}').",
                request.StaffUserId,
                staffUser.Role);

            return Error.Validation(
                "User.InvalidRole",
                "Only users with the Staff role can be assigned to a trip.");
        }

        if (trip.StaffAssignments.Any(x => x.TripId == request.TripId &&
         x.StaffUserId == request.StaffUserId && x.IsActive))
        {
            _logger.LogWarning(
                "Assign staff aborted: Staff '{StaffUserId}' is already assigned to Trip '{TripId}'.",
                request.StaffUserId,
                request.TripId);

            return Error.Conflict(
                "Trip_StaffAlreadyAssigned",
                "The staff member is already assigned to this trip.");
        }


        // Check for overlapping trips assigned to the same staff member.
        var hasOverlappingTrip = staffUser.StaffAssignments.Any(x =>
            x.TripId != request.TripId &&
            x.Trip.DepartureTime < trip.EstimatedArrivalTime &&
            x.Trip.EstimatedArrivalTime > trip.DepartureTime);

        if (hasOverlappingTrip)
        {
            _logger.LogWarning(
                "Assign staff aborted: Staff '{StaffUserId}' has another trip overlapping with Trip '{TripId}'.",
                request.StaffUserId,
                request.TripId);

            return Error.Conflict(
                "Trip.StaffScheduleConflict",
                "The staff member is already assigned to another trip during this time period.");
        }


        var assignResult = trip.AssignStaff(request.StaffUserId, DateTime.UtcNow);
        if (assignResult.IsError)
            return assignResult.Errors;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Staff '{StaffUserId}' assigned to Trip '{TripId}'.",
            request.StaffUserId,
            request.TripId);

        return Result.Updated;
    }
}