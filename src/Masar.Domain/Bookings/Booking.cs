using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;
using Masar.Domain.Stations;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using System;
using System.Collections.Generic;

namespace Masar.Domain.Bookings;

public partial class Booking : AuditableEntity
{
    public string BookingReference { get; private set; } = null!;

    public Guid UserId { get; private set; }

    public Guid TripId { get; private set; }

    public Guid BoardingStationId { get; private set; }

    public Guid AlightingStationId { get; private set; }

    public decimal TotalPrice { get; private set; }

    public PaymentStatus PaymentStatus { get; private set; }

    public DateTime? PaidAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public bool IsDelete { get; private set; }

    public virtual Station AlightingStation { get; private set; } = null!;

    public virtual Station BoardingStation { get; private set; } = null!;

    public virtual User User { get; private set; } = null!;

    public virtual ICollection<Ticket> Tickets { get; private set; } = new List<Ticket>();

    public virtual Trip Trip { get; private set; } = null!;

    private Booking() { }

    public Booking(
    Guid id,
    string bookingReference,
    Guid userId,
    Guid tripId,
    Guid boardingStationId,
    Guid alightingStationId,
    decimal totalPrice,
    DateTime expiresAt,
    List<Ticket> tickets)
        : base(id)
    {
        BookingReference = bookingReference;
        UserId = userId;
        TripId = tripId;
        BoardingStationId = boardingStationId;
        AlightingStationId = alightingStationId;
        TotalPrice = totalPrice;
        ExpiresAt = expiresAt;
        foreach (var ticket in tickets)
        {
            Tickets.Add(ticket);
        }
        IsDelete = false;
        PaymentStatus = PaymentStatus.Pending;
    }

    public static Result<Booking> Create(
    Guid id,
    string bookingReference,
    Guid userId,
    Guid tripId,
    Guid boardingStationId,
    Guid alightingStationId,
    decimal totalPrice,
    DateTime expiresAt,
    List<Ticket> tickets)
    {
        if (string.IsNullOrWhiteSpace(bookingReference))
        {
            return BookingErrors.BookingReferenceRequired;
        }

        if (userId == Guid.Empty)
        {
            return BookingErrors.UserIdRequired;
        }

        if (tripId == Guid.Empty)
        {
            return BookingErrors.TripIdRequired;
        }

        if (boardingStationId == Guid.Empty)
        {
            return BookingErrors.BoardingStationIdRequired;
        }

        if (alightingStationId == Guid.Empty)
        {
            return BookingErrors.AlightingStationIdRequired;
        }

        if (boardingStationId == alightingStationId)
        {
            return BookingErrors.SameBoardingAndAlightingStation;
        }

        if (totalPrice <= 0)
        {
            return BookingErrors.TotalPriceMustBePositive;
        }

        if (decimal.Remainder(totalPrice * 100, 1) != 0)
        {
            return BookingErrors.TotalPriceTooManyDecimalPlaces;
        }

        if (totalPrice > 9999999999999999.99m)
        {
            return BookingErrors.TotalPriceExceedsLimit;
        }

        if (expiresAt <= DateTime.Now)   
        {
            return BookingErrors.ExpiresAtInPast;
        }


        return new Booking(id, bookingReference, userId, tripId, boardingStationId, alightingStationId, totalPrice, expiresAt, tickets);

    }

    public Result<Updated> Update(
    string bookingReference,
    Guid tripId,
    Guid boardingStationId,
    Guid alightingStationId,
    decimal totalPrice,
    DateTime expiresAt)
    {

        if (PaymentStatus != PaymentStatus.Pending)
        {
            return BookingErrors.CannotUpdateNonPendingBooking;
        }

        if (string.IsNullOrWhiteSpace(bookingReference))
        {
            return BookingErrors.BookingReferenceRequired;
        }

        if (tripId == Guid.Empty)
        {
            return BookingErrors.TripIdRequired;
        }

        if (boardingStationId == Guid.Empty)
        {
            return BookingErrors.BoardingStationIdRequired;
        }

        if (alightingStationId == Guid.Empty)
        {
            return BookingErrors.AlightingStationIdRequired;
        }

        if (boardingStationId == alightingStationId)
        {
            return BookingErrors.SameBoardingAndAlightingStation;
        }

        if (totalPrice <= 0)
        {
            return BookingErrors.TotalPriceMustBePositive;
        }

        if (decimal.Remainder(totalPrice * 100, 1) != 0)
        {
            return BookingErrors.TotalPriceTooManyDecimalPlaces;
        }

        if (totalPrice > 9999999999999999.99m)
        {
            return BookingErrors.TotalPriceExceedsLimit;
        }

        if (expiresAt <= DateTime.Now)
        {
            return BookingErrors.ExpiresAtInPast;
        }


        BookingReference = bookingReference;
        TripId = tripId;
        BoardingStationId = boardingStationId;
        AlightingStationId = alightingStationId;
        TotalPrice = totalPrice;
        ExpiresAt = expiresAt;

        return Result.Updated;

    }
    public Result<Updated> MarkAsPaid(DateTime paidAtUtc)
    {
        if (IsDelete)
        {
            return Error.Conflict("Booking.Deleted", "Deleted booking cannot be paid.");
        }

        if (PaymentStatus == PaymentStatus.Paid)
        {
            return Error.Conflict("Booking.AlreadyPaid", "Booking is already paid.");
        }

        if (PaymentStatus != PaymentStatus.Pending)
        {
            return Error.Conflict("Booking.InvalidPaymentStatus", "Only pending bookings can be paid.");
        }

        if (paidAtUtc >= ExpiresAt)
        {
            return Error.Conflict("Booking.Expired", "Booking reservation has expired.");
        }

        PaymentStatus = PaymentStatus.Paid;
        PaidAt = paidAtUtc;
        return Result.Updated;
    }

    public Result<Updated> MarkAsCancelled()
    {
        if (IsDelete)
        {
            return Error.Conflict("Booking.Deleted", "Deleted booking cannot be paid.");
        }

        if (PaymentStatus == PaymentStatus.Paid)
        {
            return Error.Conflict("Booking.InvalidPaymentStatus", "Cannot cancel a paid booking.");
        }

       
        PaymentStatus = PaymentStatus.Cancelled;
        return Result.Updated;
    }

}
