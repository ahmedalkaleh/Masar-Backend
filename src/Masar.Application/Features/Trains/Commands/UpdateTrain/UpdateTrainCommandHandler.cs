using Masar.Application.Common.Interfaces;
using Masar.Domain.Trips;
using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;


namespace Masar.Application.Features.Trains.Commands.UpdateTrain
{
    public class UpdateTrainCommandHandler(IAppDbContext context, ILogger<UpdateTrainCommandHandler> logger) : IRequestHandler<UpdateTrainCommand, Result<Updated>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<UpdateTrainCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(UpdateTrainCommand request, CancellationToken cancellationToken)
        {
            var Train = await _context.Trains.FirstOrDefaultAsync(p => p.Id == request.TrainID, cancellationToken);
            if (Train is null)
            {
                _logger.LogWarning("Train update aborted. Train with id {TrainId} not found.", request.TrainID);
                return TrainErrors.TrainNotFound;
            }

            var code = request.Code.Trim();

            if (await _context.Trains.AnyAsync(x => x.Code == code && Train.Code.Trim() != code, cancellationToken))
            {
                _logger.LogWarning("Train update aborted. Train with code {TrainCode} already exists.", request.Code);
                return TrainErrors.CodeAlreadyExists;
            }

            if (!await _context.Stations.AnyAsync(x => x.Id == request.CurrentStationId, cancellationToken))
            {
                _logger.LogWarning("Train update aborted. Train with Current Station Id {CurrentStationId} not found.", request.CurrentStationId);
                return TrainErrors.CurrentStationNotFound;
            }

            if (request.CurrentStationId != Train.CurrentStationId)
            {
                var activeTrip = await _context.Trips
                    .Where(x =>
                    x.TrainId == request.TrainID &&
                    !x.IsDelete &&
                    (
                        (x.Status == TripStatus.OnTheWay || x.Status == TripStatus.Scheduled)
                    ))
                    .Select(x => new { x.Id, x.Status })
                    .FirstOrDefaultAsync(cancellationToken);

                if (activeTrip is not null)
                {
                    _logger.LogError(
                        "Train update aborted. Cannot change CurrentStationId for Train {TrainId} because it is assigned to Trip {TripId} with status {TripStatus}.",
                        request.TrainID,
                        activeTrip.Id,
                        activeTrip.Status);

                    return TrainErrors.CurrentStationCannotBeUpdated;
                }
            }

            var updatedTrainResult = Train.Update(
                code,
                request.Name,
                request.TrainType,
                request.MaxSpeedKmh,
                request.CurrentStationId);

            if (updatedTrainResult.IsError)
            {
                return updatedTrainResult.Errors;
            }

            var updatedTrain = updatedTrainResult.Value;

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Train with id {TrainId} updated successfully.", request.TrainID);
            return Result.Updated;
        }
    }
}
