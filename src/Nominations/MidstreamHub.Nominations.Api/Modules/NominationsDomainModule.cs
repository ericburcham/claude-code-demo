namespace MidstreamHub.Nominations.Api.Modules;

using Autofac;

public class NominationsDomainModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        // Domain layer has no registrations currently.
        // This module exists to establish the module-per-layer pattern.
    }
}
