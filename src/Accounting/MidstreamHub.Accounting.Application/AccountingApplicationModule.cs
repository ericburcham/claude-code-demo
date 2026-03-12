namespace MidstreamHub.Accounting.Application;

using Autofac;
using FluentValidation;
using MediatR;
using MediatR.Extensions.Autofac.DependencyInjection;
using MediatR.Extensions.Autofac.DependencyInjection.Builder;
using MidstreamHub.Infrastructure.Common;

public class AccountingApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        var assembly = typeof(AccountingApplicationModule).Assembly;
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
