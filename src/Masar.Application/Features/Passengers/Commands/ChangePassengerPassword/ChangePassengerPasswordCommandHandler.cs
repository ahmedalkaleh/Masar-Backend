using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Masar.Application.Features.Passengers.Commands.ChangePassengerPassword
{
    public class ChangePassengerPasswordCommandHandler(
        IIdentityService identityService,
        ILogger<ChangePassengerPasswordCommandHandler> logger,
        IHttpContextAccessor httpContextAccessor)
        : IRequestHandler<ChangePassengerPasswordCommand, Result<Updated>>
    {
        private readonly IIdentityService _identityService = identityService;
        private readonly ILogger<ChangePassengerPasswordCommandHandler> _logger = logger;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        public async Task<Result<Updated>> Handle(
            ChangePassengerPasswordCommand command,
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
                    "Passenger password change failed because the authenticated user's ID claim is missing or invalid.");

                return Error.Unauthorized(
                    "Invalid_User_Identity",
                    "Unable to identify the authenticated user.");
            }

            // 2. Change the passenger's password.
            var identityResult = await _identityService.ChangePasswordAsync(
                userId.ToString(),
                command.CurrentPassword,
                command.NewPassword);

            if (!identityResult.IsSuccess)
            {
                _logger.LogWarning(
                    "Passenger password change failed for user {UserId}.",
                    userId);

                return identityResult.Errors;
            }

            // 3. Log successful password change.
            _logger.LogInformation(
                "Passenger password was successfully changed for user {UserId}.",
                userId);

            return Result.Updated;
        }
    }


}
