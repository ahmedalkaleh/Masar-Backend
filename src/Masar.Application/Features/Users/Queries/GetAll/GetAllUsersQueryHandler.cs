using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Users.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Users.Queries.GetAll
{
    public class GetAllUsersQueryHandler(IAppDbContext context, ILogger<GetAllUsersQueryHandler> logger) : IRequestHandler<GetAllUsersQuery, Result<List<UserSummaryDto>>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetAllUsersQueryHandler> _logger = logger;

        public async Task<Result<List<UserSummaryDto>>> Handle(GetAllUsersQuery query, CancellationToken cancellationToken)
        {
            var users = await _context.Users
                .AsNoTracking()
                .Select(x => new UserSummaryDto
            {
                UserId = x.Id,
                Username = x.Username,
                Role = x.Role,
                Status = x.Status
            })
                .OrderBy(x => x.Username)
                .ToListAsync(cancellationToken);

            return users;
        }
    }

}
