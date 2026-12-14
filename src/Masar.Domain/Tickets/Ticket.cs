using Masar.Domain.Bookings;
using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.Seats;
namespace Masar.Domain.Tickets;

public partial class Ticket : AuditableEntity
{
    public Guid BookingId { get; private set; }

    public Guid SeatId { get; private set; }

    public string Fullname { get; private set; } = null!;

    public int StartStopOrder { get; private set; }

    public int EndStopOrder { get; private set; }

    public decimal Price { get; private set; }

    public string QrcodeHash { get; private set; } = null!;

    public TicketStatus Status { get; private set; }

    public bool IsUsed { get; private set; }

    public DateTime? BoardedAt { get; private set; }

    public bool IsDelete { get; private set; }

    public virtual Booking Booking { get; private set; } = null!;

    public virtual Seat Seat { get; private set; } = null!;

    private Ticket() { }


    private Ticket(
    Guid id,
    Guid seatId,
    string fullname,
    int startStopOrder,
    int endStopOrder,
    decimal price)
        :base(id)
    {
        SeatId = seatId;
        Fullname = fullname;
        StartStopOrder = startStopOrder;
        EndStopOrder = endStopOrder;
        Price = price;
        Status = TicketStatus.Pending;
        BoardedAt = null;
        IsDelete = false;
    }


    public static Result<Ticket> Create(
    Guid id,
    Guid seatId,
    string fullname,
    int startStopOrder,
    int endStopOrder,
    decimal price)
    {

        if (seatId == Guid.Empty)
        {
            return TicketErrors.SeatIdRequired;
        }

        if (string.IsNullOrWhiteSpace(fullname))
        {
            return TicketErrors.FullNameRequired;
        }      

        if(startStopOrder < 0)
        {
            return TicketErrors.StartStopOrderMustBePositive;
        }

        if (endStopOrder <= 0)
        {
            return TicketErrors.EndStopOrderMustBePositive;
        }

        if (price <= 0)
        {
            return TicketErrors.PriceMustBePositive;
        }

        if (decimal.Remainder(price * 100, 1) != 0)
        {
            return TicketErrors.PriceTooManyDecimalPlaces;
        }

        if (price > 9999999999999999.99m)
        {
            return TicketErrors.PriceExceedsLimit;
        }


        return new Ticket(id, seatId, fullname, startStopOrder, endStopOrder, price);

    }

    public Result<Updated> Update(
    Guid seatId,
    string fullname,
    int startStopOrder,
    int endStopOrder,
    decimal price)
    {

        if (seatId == Guid.Empty)
        {
            return TicketErrors.SeatIdRequired;
        }

        if (string.IsNullOrWhiteSpace(fullname))
        {
            return TicketErrors.FullNameRequired;
        }

        if (startStopOrder < 0)
        {
            return TicketErrors.StartStopOrderMustBePositive;
        }

        if (endStopOrder <= 0)
        {
            return TicketErrors.EndStopOrderMustBePositive;
        }

        if (price <= 0)
        {
            return TicketErrors.PriceMustBePositive;
        }

        if (decimal.Remainder(price * 100, 1) != 0)
        {
            return TicketErrors.PriceTooManyDecimalPlaces;
        }

        if (price > 9999999999999999.99m)
        {
            return TicketErrors.PriceExceedsLimit;
        }


        SeatId = seatId;
        Fullname = fullname;
        StartStopOrder = startStopOrder;
        EndStopOrder = endStopOrder;
        Price = price;

        return Result.Updated;

    }
    public void ConfirmAndAssignQrHash(string qrHash)
    {
        QrcodeHash = qrHash;
        Status = TicketStatus.Confirmed; // أو حسب الـ Enum لديك
    }
    public Result<Updated> MarkAsBoarded(DateTime boardedAtUtc)
    {
        if (IsDelete)
        {
            return Error.Conflict(
                "Ticket.Deleted",
                "Deleted ticket cannot be used.");
        }

        if (Status == TicketStatus.Cancelled)
        {
            return Error.Conflict(
                "Ticket.Cancelled",
                "Cancelled ticket cannot be used.");
        }

        if (IsUsed || Status == TicketStatus.Used)
        {
            return Error.Conflict(
                "Ticket.AlreadyUsed",
                "Ticket has already been used for boarding.");
        }

        if (Status != TicketStatus.Confirmed)
        {
            return Error.Conflict(
                "Ticket.NotConfirmed",
                "Only confirmed tickets can be used for boarding.");
        }

        IsUsed = true;
        BoardedAt = boardedAtUtc;
        Status = TicketStatus.Used;

        return Result.Updated;
    }
    public Result<Updated> Arrive()
    {
        Status = TicketStatus.Arrived;

        return Result.Updated;
    }

    public Result<Updated> Cancel()
    {
        if (IsDelete)
        {
            return Error.Conflict(
                "Ticket.Deleted",
                "Deleted ticket cannot be cancelled.");
        }

        if (IsUsed ||
            Status == TicketStatus.Used ||
            Status == TicketStatus.Arrived)
        {
            return Error.Conflict(
                "Ticket.AlreadyUsed",
                "Used or arrived ticket cannot be cancelled.");
        }

        if (Status == TicketStatus.Cancelled)
        {
            return Error.Conflict(
                "Ticket.AlreadyCancelled",
                "Ticket is already cancelled.");
        }

        if (Status == TicketStatus.Expired)
        {
            return Error.Conflict(
                "Ticket.Expired",
                "Expired ticket cannot be cancelled.");
        }

        Status = TicketStatus.Cancelled;

        return Result.Updated;
    }

}
