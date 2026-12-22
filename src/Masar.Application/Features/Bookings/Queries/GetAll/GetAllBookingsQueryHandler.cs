using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Bookings.Queries.GetAll
{
    public class GetAllBookingsQueryHandler(
    IAppDbContext context,
    ILogger<GetAllBookingsQueryHandler> logger)
        : IRequestHandler<GetAllBookingsQuery, Result<List<BookingTableDto>>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetAllBookingsQueryHandler> _logger = logger;

        public async Task<Result<List<BookingTableDto>>> Handle(
            GetAllBookingsQuery query,
            CancellationToken cancellationToken)
        {


            var bookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => !b.IsDelete)
                .OrderBy(x => x.CreatedAt)
                .Select(b => new BookingTableDto
                {
                    BookingId = b.Id,
                    UserId = b.UserId,
                    Username = b.User.Username,
                    TripId = b.TripId,
                    BoardingStationNameAr = b.BoardingStation.NameAr,
                    AlightingStationNameAr = b.AlightingStation.NameAr,
                    TotalPrice = b.TotalPrice,
                    PaymentStatus = (b.PaymentStatus == PaymentStatus.Pending) ? DateTime.Now >= b.ExpiresAt ? PaymentStatus.Expired : b.PaymentStatus : b.PaymentStatus,
                })
                .ToListAsync(cancellationToken);

            _logger.LogInformation("Retrieved All bookings");
            return bookings;
        }

    }
}
