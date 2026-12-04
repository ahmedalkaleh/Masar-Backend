using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Masar.Application.Features.Trains.Commands.ChangeTrainStatus
{
    public class ChangeTrainStatusCommandHandler(IAppDbContext context, ILogger<ChangeTrainStatusCommandHandler> logger) : IRequestHandler<ChangeTrainStatusCommand, Result<Updated>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<ChangeTrainStatusCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(ChangeTrainStatusCommand request, CancellationToken cancellationToken)
        {
            var train = await _context.Trains.FirstOrDefaultAsync(x => x.Id == request.TrainID, cancellationToken);
            if(train == null)
            {
                _logger.LogWarning("Change TrainStatus aborted. Train with id {TrainId} not found.", request.TrainID);
                return TrainErrors.TrainNotFound;
            }

            switch (request.Status)
            {
                case TrainStatus.Active:
                    {
                        if (train.Status == TrainStatus.Active)
                        {
                            _logger.LogWarning("Change TrainStatus aborted: Train '{TrainId}' is already Active.", request.TrainID);
                            return Error.Conflict("Train.AlreadyActivated", "Train is already Activated.");
                        }

                        break;
                    }

                case TrainStatus.Inactive:
                    {
                        if (train.Status == TrainStatus.Inactive)
                        {
                            if (train.Status == TrainStatus.Inactive)
                            {
                                _logger.LogWarning("Change trainstatus aborted: Train '{TrainId}' is already Inactived.", request.TrainID);
                                return Error.Conflict("Train.AlreadyInactivated", "Train is already Inactivated.");
                            }
                        }

                        break;
                    }

                case TrainStatus.Maintenance:
                    {
                        if (train.Status == TrainStatus.Maintenance)
                        {
                            if (train.Status == TrainStatus.Maintenance)
                            {
                                _logger.LogWarning("Change trainstatus aborted: Train '{TrainId}' is already Maintinanced.", request.TrainID);
                                return Error.Conflict("Train.AlreadyMaintinanced", "Train is already Maintinanced.");
                            }
                        }

                        break;
                    }

            }


            var updateTrainResult = train.Update(request.Status);

            if(updateTrainResult.IsError)
            {
                return updateTrainResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("The Status of the train with id {TrainId} has been successfully changed.", request.TrainID);
            return Result.Updated;

        }
    }
}
