using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.RouteTemplates.Commands.DeleteRouteTemplate
{
    public sealed record DeleteRouteTemplateCommand : IRequest<Result<Deleted>>
    {
        /// <summary>
        /// The RouteTemplate to be deleted.
        /// </summary>
        public Guid RouteTemplateID { get; init; }
    }
}
