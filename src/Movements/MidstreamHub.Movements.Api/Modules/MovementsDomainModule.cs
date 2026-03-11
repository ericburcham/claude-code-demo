namespace MidstreamHub.Movements.Api.Modules;

using Autofac;

public class MovementsDomainModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        // Domain layer has no registrations currently.
        // This module exists to establish the module-per-layer pattern.
    }
}
