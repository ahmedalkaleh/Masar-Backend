using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Users.Commands.ChangeUserStatus
{
    public class ChangeUserStatusCommandHandler(
        IAppDbContext context,
        IIdentityService identityService,
        ILogger<ChangeUserStatusCommandHandler> logger) : IRequestHandler<ChangeUserStatusCommand, Result<Updated>>
    {

        private readonly IAppDbContext _context = context;
        private readonly IIdentityService _identityService = identityService;

        private readonly ILogger<ChangeUserStatusCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(
            ChangeUserStatusCommand request,
            CancellationToken cancellationToken)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == request.UserID, cancellationToken);
            if (user == null)
            {
                _logger.LogWarning("Change UserStatus aborted. User with id {UserId} not found.", request.UserID);
                return UserError.UserNotFound;
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                switch (request.Status)
                {
                    case UserStatus.Active:
                        {
                            if (user.Status == UserStatus.Active)
                            {
                                _logger.LogWarning("Change UserStatus aborted: User '{UserId}' is already Active.", request.UserID);
                                return Error.Conflict("User.AlreadyActivated", "User is already Activated.");
                            }

                            break;
                        }

                    case UserStatus.Inactive:
                        {
                            if (user.Status == UserStatus.Inactive)
                            {
                                if (user.Status == UserStatus.Inactive)
                                {
                                    _logger.LogWarning("Change Userstatus aborted: User '{UserId}' is already Inactived.", request.UserID);
                                    return Error.Conflict("User.AlreadyInactivated", "User is already Inactivated.");
                                }
                            }

                            break;
                        }
                }

                // Update Domain User
                var updateUserResult = user.Update(request.Status);

                if (updateUserResult.IsError)
                {
                    return updateUserResult.Errors;
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Update Identity User
                var identityResult = await _identityService.ChangeStatus(
                    request.UserID.ToString(),
                    request.Status);

                if (!identityResult.IsSuccess)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return identityResult.Errors;
                }

                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation("The Status of the user with id {UserId} has been successfully changed.", request.UserID);
                return Result.Updated;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }

}
