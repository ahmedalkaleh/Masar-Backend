namespace Masar.Application.Common.Interfaces;

public interface IUser
{
    string? Id { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsInRole(string role);
}