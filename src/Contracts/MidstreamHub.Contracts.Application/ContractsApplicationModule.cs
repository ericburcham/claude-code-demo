namespace MidstreamHub.Contracts.Application;

using Autofac;
using FluentValidation;
using Mediator;
using MidstreamHub.Infrastructure.Common;

public class ContractsApplicationModule : Module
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
