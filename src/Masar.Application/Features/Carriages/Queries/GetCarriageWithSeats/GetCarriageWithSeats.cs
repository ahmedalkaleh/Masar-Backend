using Masar.Application.Features.Carriages.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Carriages.Queries.GetCarriageWithSeats;

public sealed record GetCarriageWithSeatsQuery(Guid CarriageId)
    : IRequest<Result<CarriageWithSeatsDto>>;