using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Users.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Users.Queries.GetById
{
    public class GetUserByIdQueryHandler(IAppDbContext context, ILogger<GetUserByIdQueryHandler> logger) : IRequestHandler<GetUserByIdQuery, Result<UserDetailsDto>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetUserByIdQueryHandler> _logger = logger;

        public async Task<Result<UserDetailsDto>> Handle(GetUserByIdQuery query, CancellationToken cancellationToken)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Select(x =>
            new UserDetailsDto
            {
                UserId = x.Id,
                Username = x.Username,
                Email = x.Person.Email,
                PhoneNumber = x.Person.PhoneNumber,
                Role = x.Role,
                Status = x.Status
            })
                .OrderBy(x => x.Username)
                .FirstOrDefaultAsync(x => x.UserId == query.UserID, cancellationToken);

            if (user == null)
            {
                _logger.LogWarning("User get aborted. User with id {UserId} not found.", query.UserID);
                return UserError.UserNotFound;
            }

            return user;
        }
    }
}
