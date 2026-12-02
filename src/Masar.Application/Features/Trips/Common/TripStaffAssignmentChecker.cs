using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Microsoft.EntityFrameworkCore;

namespace Masar.Application.Features.Trips.Common;

public static class TripStaffAssignmentChecker
{
    public static async Task<Result<Success>> EnsureAssignedAsync(
        IAppDbContext context,
        Guid tripId,
        string? currentUserId,
        bool isAdmin,
        CancellationToken ct)
    {
        if (isAdmin)
            return Result.Success;

        if (string.IsNullOrWhiteSpace(currentUserId) || !Guid.TryParse(currentUserId, out var parsedUserId) || parsedUserId == Guid.Empty)
        {
            return Error.Unauthorized(
                "Auth.Unauthorized",
                "Authenticated user ID is missing or invalid.");
        }

        var isAssigned = await context.TripStaffAssignments
            .AsNoTracking()
            .AnyAsync(a =>
                a.TripId == tripId &&
                a.StaffUserId == parsedUserId &&
                a.IsActive, ct);

        if (!isAssigned)
        {
            return Error.Forbidden(
                "Trip.Staff.NotAssigned",
                "You are not assigned as staff to this trip.");
        }

        return Result.Success;
    }
}