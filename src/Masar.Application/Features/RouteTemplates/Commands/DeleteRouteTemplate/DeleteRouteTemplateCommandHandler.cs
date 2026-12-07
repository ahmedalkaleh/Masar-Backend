using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.RouteTemplates;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.RouteTemplates.Commands.DeleteRouteTemplate
{
    public class DeleteRouteTemplateCommandHandler(IAppDbContext context, ILogger<DeleteRouteTemplateCommandHandler> logger) : IRequestHandler<DeleteRouteTemplateCommand, Result<Deleted>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<DeleteRouteTemplateCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(DeleteRouteTemplateCommand request, CancellationToken cancellationToken)
        {
            var routeTemplate = await _context.RouteTemplates.FirstOrDefaultAsync(x => x.Id == request.RouteTemplateID, cancellationToken);
            if (routeTemplate == null)
            {
                _logger.LogWarning("Delete RouteTemplate aborted. RouteTemplate with id {RouteTemplateId} not found.", request.RouteTemplateID);
                return RouteTemplateErrors.RouteTemplateNotFound;
            }

            _context.RouteTemplates.Remove(routeTemplate);

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("RouteTemplate with id {RouteTemplateId} deleted successfully.", routeTemplate.Id);
            return Result.Deleted;

        }
    }
}
