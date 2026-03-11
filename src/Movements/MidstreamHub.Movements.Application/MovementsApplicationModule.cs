namespace MidstreamHub.Movements.Application;

using Autofac;
using FluentValidation;
using MediatR;
using MediatR.Extensions.Autofac.DependencyInjection;
using MediatR.Extensions.Autofac.DependencyInjection.Builder;
using MidstreamHub.Infrastructure.Common;

public class MovementsApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        var assembly = typeof(MovementsApplicationModule).Assembly;
        var configuration = MediatRConfigurationBuilder
            .Create(assembly)
            .WithAllOpenGenericHandlerTypesRegistered()
            .Build();
        builder.RegisterMediatR(configuration);

        builder.RegisterAssemblyTypes(ThisAssembly)
            .AsClosedTypesOf(typeof(IValidator<>))
            .AsImplementedInterfaces();

        builder.RegisterGeneric(typeof(FluentValidationBehavior<,>))
            .As(typeof(IPipelineBehavior<,>));
    }
}
