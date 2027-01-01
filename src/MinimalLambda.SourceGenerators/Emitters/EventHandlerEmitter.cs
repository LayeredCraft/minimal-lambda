using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using MinimalLambda.SourceGenerators.Models;

namespace MinimalLambda.SourceGenerators.Emitters;

internal static class EventHandlerEmitter
{
    internal static void Emit(
        SourceProductionContext context,
        ImmutableArray<EventHandlerMethodInfo> infos)
    {
        if (infos.Length == 0)
            return;

        var ordered = infos
            .OrderBy(info => info.MapCallLocation.FilePath, System.StringComparer.Ordinal)
            .ThenBy(info => info.SourceSpanStart)
            .ToImmutableArray();

        var code = EmitterSource.StartFile();
        EmitterSource.AppendUsings(
            code,
            includeThreading: false,
            builderBeforeMinimalLambda: true,
            afterBuilder: "MinimalLambda.EventProcessing");
        EmitterSource.StartClass(code, "GeneratedEventProcessorExtensions");

        for (var index = 0; index < ordered.Length; index++)
            AppendInterceptor(code, ordered[index], index);

        code.AppendLine("    }");
        code.AppendLine("}");

        context.AddSource("MinimalLambda.EventHandlers.g.cs", EmitterSource.Finish(code));
    }

    private static void AppendInterceptor(
        StringBuilder code,
        EventHandlerMethodInfo call,
        int index)
    {
        var callbackParameters = string.Concat(
            call.CallbackParameters.Select(static parameter =>
                $",\n            {parameter.Type} {parameter.Name}"));
        var createTypeArguments = call.HasResponse
            ? call.HasOnError || call.HandleReturnsResult
                ? $", {call.ValueType}, {call.ResponseType}"
                : $", {call.ResponseType}"
            : "";
        var factoryArguments = (call.HasOnError, call.HasResponse) switch
        {
            (true, true) => ",\n                onError,\n                createResponse",
            (true, false) => ",\n                onError",
            (false, true) => ",\n                createResponse",
            _ => "",
        };
        var returnType = call.HandleReturnsResult ? $"Task<{call.ValueType}>" : "Task";

        code.AppendLine(
            $$"""
                      {{call.InterceptableLocationAttribute}}
                      internal static ILambdaInvocationBuilder MapEventHandlerInterceptor{{index}}(
                          this ILambdaInvocationBuilder application{{callbackParameters}})
                      {
                          ArgumentNullException.ThrowIfNull(handle);
                          var terminal = EventHandlerFactory.Create<{{call.EventType}}, {{call.ItemType}}{{createTypeArguments}}>(
                              application.Services,
                              split,
                              HandleItem{{factoryArguments}});

                          application.Handle(terminal);
                          if (!application.Properties.ContainsKey("__EventFeatureProvider"))
                              application.Properties["__EventFeatureProvider"] = application.Services
                                  .GetRequiredService<IEventFeatureProviderFactory>().Create<{{call.EventType}}>();
              """);

        if (call.HasResponse)
            code.AppendLine(
                $$"""
                              if (!application.Properties.ContainsKey("__ResponseFeatureProvider"))
                                  application.Properties["__ResponseFeatureProvider"] = application.Services
                                      .GetRequiredService<IResponseFeatureProviderFactory>().Create<{{call.ResponseType}}>();
                  """);

        code.AppendLine(
            $$"""
                          return application;

                          {{returnType}} HandleItem(
                              {{call.ItemType}} item,
                              IServiceProvider serviceProvider,
                              IEventProcessingContext processingContext)
                          {
              """);

        if (call.HasAnyFromKeyedServices)
            code.AppendLine(
                """
                                if (serviceProvider.GetService<IServiceProviderIsService>() is not IServiceProviderIsKeyedService)
                                    throw new InvalidOperationException(
                                        $"Unable to resolve service referenced by {nameof(FromKeyedServicesAttribute)}. The service provider doesn't support keyed services.");
                """);

        foreach (var parameter in call.HandlerParameters)
            code.AppendLine(
                $"                var arg{parameter.Ordinal} = {parameter.Assignment};");

        code.AppendLine(
            $$"""
                              return handle({{call.HandlerArguments}});
                          }
                      }
              """);
    }
}
