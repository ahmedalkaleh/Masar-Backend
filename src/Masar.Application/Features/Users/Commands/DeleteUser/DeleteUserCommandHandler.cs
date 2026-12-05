using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Users.Commands.DeleteUser
{
    public class DeleteUserCommandHandler(
        IAppDbContext context,
        IIdentityService identityService,
        ILogger<DeleteUserCommandHandler> logger) : IRequestHandler<DeleteUserCommand, Result<Deleted>>
    {

        private readonly IAppDbContext _context = context;
        private readonly IIdentityService _identityService = identityService;

        private readonly ILogger<DeleteUserCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(
            DeleteUserCommand request,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(
                        x => x.Id == request.UserID,
                        cancellationToken);

                if (user == null)
                {
                    _logger.LogWarning("Delete User aborted. User with id {UserId} not found.", request.UserID);
                    return UserError.UserNotFound;
                }

                // Delete Domain User
                var deletedUserResult = user.Delete();

                if (deletedUserResult.IsError)
                {
                    return deletedUserResult.Errors;
                }


                await _context.SaveChangesAsync(cancellationToken);

                // Delete Identity User
                var identityResult = await _identityService.DeleteUserAsync(
                    request.UserID.ToString());

                if (!identityResult.IsSuccess)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return identityResult.Errors;
                }

                await transaction.CommitAsync(cancellationToken);

                return Result.Deleted;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}
