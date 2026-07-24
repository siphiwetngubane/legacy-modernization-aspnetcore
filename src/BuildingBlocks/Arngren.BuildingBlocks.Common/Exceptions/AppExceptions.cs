namespace Arngren.BuildingBlocks.Common.Exceptions;

/// <summary>Business-rule violation. Surfaces as HTTP 400.</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

/// <summary>Requested aggregate does not exist. Surfaces as HTTP 404.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }

    public static NotFoundException For(string entity, object key) =>
        new($"{entity} '{key}' was not found.");
}

/// <summary>State conflict (duplicate key, invalid transition). Surfaces as HTTP 409.</summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message) : base(message) { }
}
