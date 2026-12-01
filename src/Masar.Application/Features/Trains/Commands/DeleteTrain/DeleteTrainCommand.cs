using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trains.Commands.DeleteTrain
{
    public sealed record DeleteTrainCommand : IRequest<Result<Deleted>>
    {
        /// <summary>
        /// The Train to be change Status.
        /// </summary>
        public Guid TrainID { get; init; }

    }
}
