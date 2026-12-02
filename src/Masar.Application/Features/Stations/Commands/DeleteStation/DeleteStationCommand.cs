using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Stations.Commands.DeleteStation
{
    public sealed record DeleteStationCommand : IRequest<Result<Deleted>>
    {
        /// <summary>
        /// The station to be deleted.
        /// </summary>
        public Guid StationID { get; init; }
    }
}
