using Masar.Application.Features.RouteTemplates.Commands.DeleteRouteTemplate;
using Masar.Domain.Common.Results;
using Masar.Domain.Stations;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using Masar.Domain.Seats;

namespace Masar.Application.Features.Carriages.Commands.DeleteCarriage
{
    public sealed record DeleteCarriageCommand : IRequest<Result<Deleted>>
    {
        /// <summary>
        /// The Carriage to be deleted.
        /// </summary>
        public Guid CarriageID { get; init; }
    }

}
