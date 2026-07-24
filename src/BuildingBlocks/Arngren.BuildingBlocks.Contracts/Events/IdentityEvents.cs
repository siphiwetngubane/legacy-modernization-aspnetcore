namespace Arngren.BuildingBlocks.Contracts.Events;

public sealed record UserRegisteredIntegrationEvent(
    Guid UserId,
    string Email,
    string FullName) : IntegrationEvent;
