using Masar.Domain.Common.Results;
using Masar.Domain.Identity;
using MediatR;

namespace Masar.Application.Features.Identity.Queries.GenerateTokens;

public record GenerateTokenQuery(
    string UserName,
    string Password,
    Role Role) : IRequest<Result<TokenResponse>>;