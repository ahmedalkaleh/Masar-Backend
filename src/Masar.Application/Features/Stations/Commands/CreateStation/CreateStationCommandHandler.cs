using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Stations.Dtos;
using Masar.Application.Features.Stations.Mappers;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Masar.Domain.Stations;
namespace Masar.Application.Features.Stations.Commands.CreateStation
{
    public class CreateStationCommandHandler(IAppDbContext context, ILogger<CreateStationCommandHandler> logger) : IRequestHandler<CreateStationCommand, Result<StationDto>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<CreateStationCommandHandler> _logger = logger;

        public async Task<Result<StationDto>> Handle(CreateStationCommand command,CancellationToken cancellationToken)
        {
            if(await _context.Stations.AnyAsync(x => x.NameAr == command.NameAr && x.Governorate == command.Governorate, cancellationToken))
            {
                return StationErrors.DuplicateArabicName;
            }

            if (await _context.Stations.AnyAsync(x => x.NameEn == command.NameEn && x.Governorate == command.Governorate, cancellationToken))
            {
                return StationErrors.DuplicateEnglishName;
            }

            if (await _context.Stations.AnyAsync(x => x.Latitude == command.Latitude && x.Longitude == command.Longitude, cancellationToken))
            {
                return StationErrors.DuplicateCoordinates;
            }

            var createStationResult = Masar.Domain.Stations.Station.Create(Guid.NewGuid(), command.NameAr, command.NameEn,
                command.Type, command.Latitude, command.Longitude, command.Governorate, command.CustomsDelayMinutes);


            if(createStationResult.IsError)
            {
                return createStationResult.Errors;
            }

            await _context.Stations.AddAsync(createStationResult.Value);

            await _context.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("Station created successfully. Id: {StationId}", createStationResult.Value.Id);
            return createStationResult.Value.ToDto();

        }
    }
    
}
