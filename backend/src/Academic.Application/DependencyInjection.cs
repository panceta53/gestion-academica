using System.Reflection;
using Academic.Application.Common.Handlers;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Academic.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddUseCases(typeof(DependencyInjection).Assembly);

    /// <summary>
    /// Registers the validators and handlers of an assembly; every handler is resolved behind validation.
    /// </summary>
    public static IServiceCollection AddUseCases(this IServiceCollection services, Assembly assembly)
    {
        var concreteTypes = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false });

        foreach (var type in concreteTypes)
        {
            foreach (var contract in type.GetInterfaces().Where(contract => contract.IsGenericType))
            {
                var definition = contract.GetGenericTypeDefinition();
                if (definition == typeof(IValidator<>))
                {
                    services.TryAddEnumerable(ServiceDescriptor.Scoped(contract, type));
                }
                else if (definition == typeof(ICommandHandler<,>))
                {
                    services.AddValidated(contract, type, typeof(ValidatingCommandHandler<,>));
                }
                else if (definition == typeof(IQueryHandler<,>))
                {
                    services.AddValidated(contract, type, typeof(ValidatingQueryHandler<,>));
                }
            }
        }

        return services;
    }

    private static void AddValidated(this IServiceCollection services, Type contract, Type handler, Type decorator)
    {
        var closedDecorator = decorator.MakeGenericType(contract.GetGenericArguments());

        services.TryAddScoped(handler);
        services.AddScoped(contract, provider =>
            ActivatorUtilities.CreateInstance(provider, closedDecorator, provider.GetRequiredService(handler)));
    }
}
