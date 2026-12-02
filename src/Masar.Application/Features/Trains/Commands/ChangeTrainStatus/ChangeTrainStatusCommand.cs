using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trains.Commands.ChangeTrainStatus
{
    public sealed record ChangeTrainStatusCommand : IRequest<Result<Updated>>
    {
        /// <summary>
        /// The Train to be change Status.
        /// </summary>
        public Guid TrainID { get; init; }

        /// <summary>
        /// The Status of the train.
        /// 0 = Active, 1 = Inactive, 2 = Maintenance.
        /// </summary>
        public TrainStatus Status { get; init; }
    }
}
