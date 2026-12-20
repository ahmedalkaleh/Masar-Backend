using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Users.Dtos;
using Masar.Application.Features.Users.Mappers;
using Masar.Domain.Common.Results;
using Masar.Domain.Persons;
using Masar.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Masar.Application.Features.Users.Commands.CreateUser
{
    public class CreateUserCommandHandler(
        IAppDbContext context,
        IIdentityService identityService,
        ILogger<CreateUserCommandHandler> logger) : IRequestHandler<CreateUserCommand, Result<UserDto>>
    {
        private readonly IAppDbContext _context = context;
        private readonly IIdentityService _identityService = identityService;
        private readonly ILogger<CreateUserCommandHandler> _logger = logger;

        public async Task<Result<UserDto>> Handle(CreateUserCommand command, CancellationToken cancellationToken)
        {
            //// 1. التأكد من وجود الشخص (Person)
            //var personExists = await _context.Persons.AnyAsync(p => p.Id == command.PersonId, cancellationToken);
            //if (!personExists)
            //{
            //    _logger.LogWarning("User creation aborted. Person with ID {PersonId} was not found.", command.PersonId);
            //    return Error.NotFound("Person_Not_Found", $"Person with ID {command.PersonId} was not found.");
            //}

            // 2. التحقق المسبق من عدم وجود مستخدم مرتبط بهذا الشخص
            // var userExists = await _context.Users.AnyAsync(u => u.PersonId == command.PersonId, cancellationToken);
            //if (userExists)
            //{
            //  _logger.LogWarning("User creation aborted. A user account already exists for the person with ID {PersonId}.", command.PersonId);
            // return Error.Conflict("User_Already_Exists", "A user account already exists for this person.");
            //}

            var newGuid = Guid.NewGuid();

            using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {

                try
                {

                    if (await _context.Persons.AnyAsync(x => x.Email.Trim() == command.Person.Email.Trim(), cancellationToken))
                    {
                        _logger.LogWarning("User creation aborted. A person with this email already exists..");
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
                        command.Role,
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
                        command.Role.ToString());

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