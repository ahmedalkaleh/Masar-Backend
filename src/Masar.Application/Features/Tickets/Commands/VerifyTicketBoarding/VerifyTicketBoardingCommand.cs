using Masar.Application.Features.Tickets.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Tickets.Commands.VerifyTicketBoarding;

public sealed record VerifyTicketBoardingCommand(string QrcodeHash)
    : IRequest<Result<VerifyBoardingResultDto>>;