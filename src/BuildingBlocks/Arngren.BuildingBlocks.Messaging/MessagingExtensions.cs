using Arngren.BuildingBlocks.Contracts;
using Arngren.BuildingBlocks.Messaging.InMemory;
using Arngren.BuildingBlocks.Messaging.RabbitMq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arngren.BuildingBlocks.Messaging;

public sealed class MessagingBuilder
{
    private readonly IServiceCollection _services;
    private readonly SubscriptionRegistry _registry;

    internal MessagingBuilder(IServiceCollection services, SubscriptionRegistry registry)
    {
        _services = services;
        _registry = registry;
    }

    /// <summary>Registers a handler and binds its event to this service's queue.</summary>
    public MessagingBuilder Subscribe<TEvent, THandler>()
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        _services.AddScoped<THandler>();
        _services.AddScoped<IIntegrationEventHandler<TEvent>, THandler>();
        _registry.Add(typeof(TEvent), typeof(THandler));
        return this;
    }
}

public static class MessagingExtensions
{
    public static IServiceCollection AddArngrenMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<MessagingBuilder>? configure = null)
    {
        var section = configuration.GetSection(EventBusOptions.SectionName);
        services.Configure<EventBusOptions>(section);

        var options = section.Get<EventBusOptions>() ?? new EventBusOptions();

        var registry = new SubscriptionRegistry();
        configure?.Invoke(new MessagingBuilder(services, registry));
        services.AddSingleton(registry);

        if (string.Equals(options.Provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IEventBus, LoggingEventBus>();
        }
        else
        {
            services.AddSingleton<RabbitMqConnectionProvider>();
            services.AddSingleton<IEventBus, RabbitMqEventBus>();
            services.AddHostedService<RabbitMqSubscriberService>();
        }

        return services;
    }
}
