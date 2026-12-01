using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.RouteSegments.Commands.DeleteRouteSegment
{
    public sealed record DeleteRouteSegmentCommand : IRequest<Result<Deleted>>
    {
        /// <summary>
        /// The route segment to be deleted.
        /// </summary>
        public Guid RouteSegmentID { get; init; }
    }
}
