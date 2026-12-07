using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.Seats;
using Masar.Domain.Trains;
using System;
using System.Collections.Generic;

namespace Masar.Domain.Carriages;

public partial class Carriage : AuditableEntity
{
    public Guid TrainId { get; private set; }

    public int CarriageNumber { get; private set; }


    public short TotalSeats { get; private set; }

    public bool IsDelete { get; private set; }

    public virtual ICollection<Seat> Seats { get; private set; } = new List<Seat>();

    public virtual Train Train { get; private set; } = null!;

    private Carriage() { }


    private Carriage(
    Guid id,
    Guid trainId,
    int carriageNumber,
    short totalSeats)
        :base(id)
    {
        TrainId = trainId;
        CarriageNumber = carriageNumber;
        TotalSeats = totalSeats;

        IsDelete = false;
    }

    public static Result<Carriage> Create(
    Guid id,
    Guid trainId,
    int carriageNumber,
    short totalSeats)
    {
        if(trainId == Guid.Empty)
        {
            return CarriageErrors.TrainIdRequired;
        }

        if(carriageNumber < 0)
        {
            return CarriageErrors.InvalidCarriageNumber;
        }
        if (totalSeats < 0 || totalSeats > 500)
        {
            return CarriageErrors.InvalidTotalSeats;
        }

        return new Carriage(id, trainId, carriageNumber, totalSeats);

    }


    public Result<Updated> Update(Guid trainId,int carriageNumber,short totalSeats)
    {
        if (trainId == Guid.Empty)
        {
            return CarriageErrors.TrainIdRequired;
        }

        if (carriageNumber < 0)
        {
            return CarriageErrors.InvalidCarriageNumber;
        }

        

        if (totalSeats <= 0)
        {
            return CarriageErrors.InvalidTotalSeats;
        }

        TrainId = trainId;
        CarriageNumber = carriageNumber;
        TotalSeats = totalSeats;

        return Result.Updated;
    }

    public Result<Deleted> Delete()
    {
        IsDelete = true;

        return Result.Deleted;
    }
}
