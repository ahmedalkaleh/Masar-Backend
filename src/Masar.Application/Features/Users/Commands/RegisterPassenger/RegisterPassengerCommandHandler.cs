using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Users.Dtos;
using Masar.Application.Features.Users.Mappers;
using Masar.Domain.Common.Results;
using Masar.Domain.Identity;
using Masar.Domain.Persons;
using Masar.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Users.Commands.RegisterPassenger
{
    public class RegisterPassengerCommandHandler(
    IAppDbContext context,
    IIdentityService identityService,
    ILogger<RegisterPassengerCommandHandler> logger) : IRequestHandler<RegisterPassengerCommand, Result<UserDto>>
    {
        private readonly IAppDbContext _context = context;
        private readonly IIdentityService _identityService = identityService;
        private readonly ILogger<RegisterPassengerCommandHandler> _logger = logger;

        public async Task<Result<UserDto>> Handle(RegisterPassengerCommand command, CancellationToken cancellationToken)
        {
            var newGuid = Guid.NewGuid();

            using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {

                try
                {

                    if (await _context.Persons.AnyAsync(x => x.Email.Trim() == command.Person.Email.Trim(), cancellationToken))
                    {
                        _logger.LogWarning("Register passenger aborted. A person with this email already exists..");
                        return PersonErrors.EmailAlreadyExists;
                    }

                    var createPersonResult = Masar.Domain.Persons.Person.Create(Guid.NewGuid(), command.Person.FullName.Trim(), command.Person.Email.Trim().ToLower(), command.Person.PhoneNumber.Trim());
                    if (createPersonResult.IsError)
                    {
                        return createPersonResult.Errors;
                    }


                    // 3. إنشاء كيان الـ Domain والتحقق منه
                    var createUserResult = User.Create(
                        newGuid,
                        command.Username.Trim(),
                        Role.Passenger,
                        createPersonResult.Value
                    );

                    if (createUserResult.IsError)
                    {
                        return createUserResult.Errors;
                    }

                    // 5. حفظ الـ Domain User في قاعدة البيانات
                    _context.Users.Add(createUserResult.Value);
                    await _context.SaveChangesAsync(cancellationToken);


                    // 4. إنشاء المستخدم في Identity عبر IIdentityService بدلاً من UserManager المباشر
                    // 4. إنشاء المستخدم في Identity مع إسناد الدور
                    var identityResult = await _identityService.CreateUserAsync(
                        newGuid.ToString(),
                        command.Username.Trim(),
                        command.Password,
                        Role.Passenger.ToString());

                    if (!identityResult.IsSuccess)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return identityResult.Errors;
                    }

                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation("User with ID {UserId} created successfully.", newGuid);
                    return createUserResult.Value.ToDto();
                }
                catch
                {
                    _logger.LogWarning("Failed to save the new user with ID {UserId} to the database. Rolling back Identity creation.", newGuid);
                    await transaction.RollbackAsync(cancellationToken);
                    throw;
                }

            }

        }

    }
}
