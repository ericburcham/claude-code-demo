namespace MidstreamHub.Movements.Application;

using Autofac;
using FluentValidation;
using Mediator;
using MidstreamHub.Infrastructure.Common;

public class MovementsApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterAssemblyTypes(ThisAssembly)
            .AsClosedTypesOf(typeof(IValidator<>))
            .AsImplementedInterfaces();

        builder.RegisterGeneric(typeof(FluentValidationBehavior<,>))
            .As(typeof(IPipelineBehavior<,>));
    }
}
