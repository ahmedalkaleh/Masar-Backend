using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Stations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Masar.Application.Features.Stations.Commands.UpdateStation
{
    public class UpdateStationCommandHandler(IAppDbContext context, ILogger<UpdateStationCommandHandler> logger) : IRequestHandler<UpdateStationCommand, Result<Updated>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<UpdateStationCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(UpdateStationCommand request, CancellationToken cancellationToken)
        {
            var station = await _context.Stations.FirstOrDefaultAsync(x => x.Id == request.StationID, cancellationToken);
            if (station is null)
            {
                _logger.LogWarning("Station update aborted. Station with id {StationId} not found.", request.StationID);
                return StationErrors.StationNotFound;
            }


            if (await _context.Stations.AnyAsync(x => x.NameAr == request.NameAr && x.Governorate == request.Governorate && x.Id != station.Id, cancellationToken))
            {
                return StationErrors.DuplicateArabicName;
            }

            if (await _context.Stations.AnyAsync(x => x.NameEn == request.NameEn && x.Governorate == request.Governorate && x.Id != station.Id, cancellationToken))
            {
                return StationErrors.DuplicateEnglishName;
            }

            if (await _context.Stations.AnyAsync(x => x.Latitude == request.Latitude && x.Longitude == request.Longitude && x.Id != station.Id, cancellationToken))
            {
                return StationErrors.DuplicateCoordinates;
            }


            var updatedStationResult = station.Update(
                request.NameAr, request.NameEn, request.Type, request.Latitude,
                request.Longitude, request.Governorate, request.CustomsDelayMinutes);

            if(updatedStationResult.IsError)
            {
                return updatedStationResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Station with id {StationId} updated successfully.", station.Id);
            return Result.Updated;


        }
    }
}
