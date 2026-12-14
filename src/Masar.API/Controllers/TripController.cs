using Masar.Application.Features.Stations.Dtos;
using Masar.Application.Features.Stations.Queries.GetAllStations;
using Masar.Application.Features.Stations.Queries.GetById;
using Masar.Application.Features.TrainLiveLocations.Commands.UpdateTrainLiveLocation;
using Masar.Application.Features.TrainLiveLocations.Queries.GetLatestTrainLiveLocation;
using Masar.Application.Features.TrainLiveLocations.Queries.GetTrainLiveLocationHistory;
using Masar.Application.Features.Trips.Commands.AssignStaffToTrip;
using Masar.Application.Features.Trips.Commands.CancelTrip;
using Masar.Application.Features.Trips.Commands.CompleteTrip;
using Masar.Application.Features.Trips.Commands.CreateTrip;
using Masar.Application.Features.Trips.Commands.OnTheWayTrip;
using Masar.Application.Features.Trips.Commands.RescheduleTrip;
using Masar.Application.Features.Trips.Commands.UnassignStaffFromTrip;
using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Queries.GetAll;
using Masar.Application.Features.Trips.Queries.GetById;
using Masar.Application.Features.Trips.Queries.GetByTrainId;
using Masar.Application.Features.Trips.Queries.GetTripCarriages;
using Masar.Application.Features.Trips.Queries.GetTripCarriageSeats;
using Masar.Application.Features.Trips.Queries.GetTripCarriagesForPassenger;
using Masar.Application.Features.Trips.Queries.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Route("api/Trips")]
    public class TripController(ISender sender) : ApiController
    {
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ProducesResponseType(typeof(TripDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new Trip.")]
        [EndpointDescription("Adds a new Trip to the system.")]
        [EndpointName("CreateTrip")]
        public async Task<IActionResult> CreateTrip([FromBody] CreateTripCommand request, CancellationToken cancellationToken)
        {
            var result = await sender.Send(request, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:guid}/start")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [EndpointSummary("Starts a trip.")]
        [EndpointDescription("Starts a scheduled trip.")]
        [EndpointName("StartTrip")]
        public async Task<IActionResult> Start(Guid id, CancellationToken cancellationToken)
        {
            var command = new StartTripCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.Match(_ => NoContent(), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:guid}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [EndpointSummary("Cancels a trip.")]
        [EndpointDescription("Cancels a scheduled or on-the-way trip.")]
        [EndpointName("CancelTrip")]
        public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
        {
            var command = new CancelTripCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.Match(_ => NoContent(), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:guid}/complete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [EndpointSummary("Completes a trip.")]
        [EndpointDescription("Completes a scheduled trip.")]
        [EndpointName("CompleteTrip")]
        public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
        {
            var command = new CompleteTripCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.Match(_ => NoContent(), Problem);
        }


        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:guid}/reschedule")]
        [ProducesResponseType(typeof(TripDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [EndpointSummary("Reschedules a trip's departure time.")]
        [EndpointDescription("Updates trip departure time, recalculates stops and arrival time, and validates schedule and track collisions.")]
        [EndpointName("RescheduleTrip")]
        public async Task<IActionResult> Reschedule(
            Guid id,
            [FromBody] DateTime newDepartureTime,
            CancellationToken cancellationToken)
        {
            var command = new RescheduleTripCommand(id, newDepartureTime);
            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpPost("live-location")]
        [Authorize(Roles = "Admin,Staff")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [EndpointSummary("Updates the live location of a train.")]
        public async Task<IActionResult> UpdateLiveLocation(
            [FromBody] UpdateTrainLiveLocationCommand command,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(command, cancellationToken);

            return result.Match(
                _ => Ok(new { Message = "Train location updated successfully." }),
                Problem);
        }

        [HttpPost("live-location/history")]
        [Authorize(Roles = "Admin,Staff")]
        [ProducesResponseType(typeof(TrainLiveLocationHistoryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [EndpointSummary("Gets the location history of a train trip.")]
        public async Task<IActionResult> GetLiveLocationHistory(
            [FromBody] GetTrainLiveLocationHistoryQuery query,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(query, cancellationToken);

            return result.Match(
                history => Ok(history),
                Problem);
        }

        [HttpGet("by-train/{trainId:guid}")]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(List<TripDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrieve trips by Train Id.")]
        [EndpointDescription("Fetches all trips for a specific train ordered from future to past.")]
        [EndpointName("GetTripsByTrainId")]
        public async Task<IActionResult> GetByTrainId(Guid trainId, CancellationToken cancellationToken)
        {
            var query = new GetTripsByTrainIdQuery(trainId);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(TripDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrive trip by Id.")]
        [EndpointDescription("Fetches detailed information for a specific trip using its unique identifier.")]
        [EndpointName("GetTripById")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetTripByIdQuery(id);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet("{tripId:guid}/live-location")]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(TrainLiveLocationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [EndpointSummary("Gets the latest live location of a train.")]
        public async Task<IActionResult> GetLatestLiveLocation(
            Guid tripId,
            CancellationToken cancellationToken)
        {
            var query = new GetLatestTrainLiveLocationQuery(tripId);

            var result = await sender.Send(query, cancellationToken);

            return result.Match(
                location => Ok(location),
                Problem);
        }

        [HttpGet()]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(TripSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrivea all trips")]
        [EndpointDescription("Retrivea list of all trips registered in the system.")]
        [EndpointName("GetAllTrips")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var query = new GetAllTripsQuery();
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet("search")]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(List<TripSearchResultDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Search available trips between two stations on a specific date.")]
        [EndpointDescription("Returns all matching trips where fromStation and toStation appear in order as origin/destination or intermediate stops.")]
        [EndpointName("SearchTrips")]
        public async Task<IActionResult> SearchTrips(
            [FromQuery] Guid fromStationId,
            [FromQuery] Guid toStationId,
            [FromQuery] DateOnly travelDate,
            CancellationToken cancellationToken)
        {
            var query = new SearchTripsQuery(fromStationId, toStationId, travelDate);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{tripId:guid}/staff/{staffUserId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [EndpointSummary("Assigns a staff member to a trip.")]
        [EndpointDescription("Assigns an active user with the Staff role to operate and verify tickets on a specific trip.")]
        [EndpointName("AssignStaffToTrip")]
        public async Task<IActionResult> AssignStaff(Guid tripId, Guid staffUserId, CancellationToken cancellationToken)
        {
            var command = new AssignStaffToTripCommand
            {
                TripId = tripId,
                StaffUserId = staffUserId
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(_ => NoContent(), Problem);
        }


        [Authorize(Roles = "Admin")]
        [HttpDelete("{tripId:guid}/staff/{staffUserId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [EndpointSummary("Unassigns a staff member from a trip.")]
        [EndpointDescription("Deactivates a staff member's assignment on a specific trip.")]
        [EndpointName("UnassignStaffFromTrip")]
        public async Task<IActionResult> UnassignStaff(Guid tripId, Guid staffUserId, CancellationToken cancellationToken)
        {
            var command = new UnassignStaffFromTripCommand
            {
                TripId = tripId,
                StaffUserId = staffUserId
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(_ => NoContent(), Problem);
        }


        [Authorize(Roles = "Admin")]
        [HttpGet("{tripId:guid}/carriages")]
        [ProducesResponseType(typeof(TripCarriagesDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [EndpointSummary("Gets carriages and seat statistics for a trip.")]
        [EndpointDescription("Returns all carriages belonging to the train assigned to the specified trip, including total seats, confirmed tickets, and used tickets.")]
        [EndpointName("GetTripCarriages")]
        public async Task<IActionResult> GetTripCarriages(
         Guid tripId,
         CancellationToken ct)
        {
            var result = await sender.Send(
                new GetTripCarriagesQuery(tripId),
                ct);

            return result.Match(Ok, Problem);
        }


        [Authorize(Roles = "Admin")]
        [HttpGet("{tripId:guid}/carriages/{carriageId:guid}/seats")]
        [ProducesResponseType(typeof(TripCarriageSeatsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [EndpointSummary("Gets seats and their booking status for a carriage in a trip.")]
        [EndpointName("GetTripCarriageSeats")]
        public async Task<IActionResult> GetTripCarriageSeats(
        Guid tripId,
        Guid carriageId,
        CancellationToken ct)
        {
            var result = await sender.Send(
                new GetTripCarriageSeatsQuery(tripId, carriageId),
                ct);

            return result.Match(Ok, Problem);
        }


        [Authorize(Roles = "Admin,Passenger")]
        [HttpGet("trips/{tripId:guid}/carriages")]
        [ProducesResponseType(typeof(List<TripCarriagesWithDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrieves trip carriages for a passenger.")]
        [EndpointDescription("Returns all active carriages of the specified trip, including total seats and booked seats.")]
        [EndpointName("GetTripCarriagesForPassenger")]
        public async Task<IActionResult> GetTripCarriagesForPassenger(
            [FromRoute] Guid tripId,
            CancellationToken ct)
        {
            var query = new GetTripCarriagesForPassengerQuery(tripId);

            var result = await sender.Send(query, ct);

            return result.Match(
                response => Ok(response),
                Problem);
        }



    }
}