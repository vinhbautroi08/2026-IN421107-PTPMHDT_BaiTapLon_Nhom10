using DormHub.Domain.Common;

namespace DormHub.Application.Shared;

// Contracts that belong to TV1. TV3 only depends on them.

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IAuditLogger
{
    Task LogAsync(string action, string entityName, string entityId, object? details = null, CancellationToken ct = default);
}

public interface ICurrentUser
{
    Guid UserId { get; }
    string Role { get; }          // Admin, Manager, Guard, Student
    Guid? StudentId { get; }      // set only when Role == Student
}

/// <summary>Missing resource (mapped to 404).</summary>
public sealed class NotFoundException(string errorCode, string message) : DomainException(errorCode, message, ErrorKind.NotFound);