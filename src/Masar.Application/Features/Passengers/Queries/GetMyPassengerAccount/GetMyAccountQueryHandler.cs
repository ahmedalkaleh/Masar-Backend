using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Passengers.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Masar.Application.Features.Passengers.Queries.GetMyPassengerAccount
{
    public class GetMyAccountQueryHandler(
        IAppDbContext context,
        ILogger<GetMyAccountQueryHandler> logger,
        IHttpContextAccessor httpContextAccessor)
        : IRequestHandler<GetMyAccountQuery, Result<AccountDto>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetMyAccountQueryHandler> _logger = logger;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        public async Task<Result<AccountDto>> Handle(
            GetMyAccountQuery query,
            CancellationToken cancellationToken)
        {
            // 1. Extract the authenticated user's ID from JWT claims.
            var userIdClaim = _httpContextAccessor.HttpContext?
                .User
                .FindFirst(ClaimTypes.NameIdentifier)?
                .Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                _logger.LogWarning(
                    "Failed to retrieve passenger account because the authenticated user's ID claim is missing or invalid.");

                return Error.Unauthorized(
                    "Invalid_User_Identity",
                    "Unable to identify the authenticated user.");
            }

            // 2. Retrieve the passenger account.
            var passenger = await _context.Users
                .AsNoTracking()
                .Where(x => x.Id == userId &&
                            (x.Role == Domain.Identity.Role.Passenger || x.Role == Domain.Identity.Role.Staff))
                .Select(x => new AccountDto
                {
                    UserId = x.Id,
                    Username = x.Username,
                    Email = x.Person.Email,
                    PhoneNumber = x.Person.PhoneNumber
                })
                .FirstOrDefaultAsync(cancellationToken);

            // 3. Handle missing passenger account.
            if (passenger is null)
            {
                _logger.LogWarning(
                    "Failed to retrieve passenger account. No passenger account was found for user ID {UserId}.",
                    userId);

                return Error.NotFound(
                    "Passenger_Account_Not_Found",
                    "Passenger account was not found.");
            }

            // 4. Return the passenger account.
            return passenger;
        }
    }

}