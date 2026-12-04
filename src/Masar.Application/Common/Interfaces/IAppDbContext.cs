using System;
using System.Collections.Generic;
using System.Text;
using Masar.Domain.Bookings;
using Masar.Domain.Carriages;
using Masar.Domain.Users;
using Masar.Domain.Persons;
using Masar.Domain.Identity;
using Masar.Domain.RouteSegments;
using Masar.Domain.Seats;
using Masar.Domain.Stations;
using Masar.Domain.SystemAuditLogs;
using Masar.Domain.Tickets;
using Masar.Domain.TrainLiveLocations;
using Masar.Domain.Trains;
using Masar.Domain.Trips;
using Masar.Domain.TripStops;
using Microsoft.EntityFrameworkCore;
using Masar.Domain.RouteTemplates;
using Masar.Domain.RouteTemplateStops;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Masar.Application.Common.Interfaces
{
    public interface IAppDbContext
    {
        public DatabaseFacade Database { get; }
        public DbSet<Booking> Bookings { get; }
        public DbSet<Carriage> Carriages { get; }
        public DbSet<Person> Persons { get; }
        public DbSet<RouteSegment> RouteSegments { get; }
        public DbSet<Seat> Seats { get; }
        public DbSet<Station> Stations { get; }
        public DbSet<SystemAuditLog> SystemAuditLogs { get; }
        public DbSet<Ticket> Tickets { get; }
        public DbSet<Train> Trains { get; }
        public DbSet<TrainLiveLocation> TrainLiveLocations { get; }
        public DbSet<Trip> Trips { get; }
        public DbSet<TripStop> TripStops { get; }
        public DbSet<User> Users { get; }
        public DbSet<RefreshToken> RefreshTokens { get; }
        public DbSet<RouteTemplate> RouteTemplates { get; }
        public DbSet<RouteTemplateStop> RouteTemplateStops { get; }
        public DbSet<TripStaffAssignment> TripStaffAssignments { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
