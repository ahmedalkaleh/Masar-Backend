using FluentValidation;

namespace Masar.Application.Features.Tickets.Commands.CancelTicket
{
    public class CancelTicketCommandValidator
    : AbstractValidator<CancelTicketCommand>
    {
        public CancelTicketCommandValidator()
        {
            RuleFor(x => x.TicketId)
                .NotEmpty()
                .WithMessage("Ticket ID is required.");
        }
    }
}
