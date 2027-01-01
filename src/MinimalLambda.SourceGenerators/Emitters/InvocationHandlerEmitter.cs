using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using MinimalLambda.SourceGenerators.Models;

namespace MinimalLambda.SourceGenerators.Emitters;

internal static class InvocationHandlerEmitter
{
    internal static void Emit(
        SourceProductionContext context,
        ImmutableArray<MapHandlerMethodInfo> infos)
    {
        if (infos.Length == 0)
            return;

        var code = EmitterSource.StartFile();
        EmitterSource.AppendUsings(code);
        EmitterSource.StartClass(code, "GeneratedLambdaInvocationBuilderExtensions");
        code.AppendLine(
            """
                    private const string EventFeatureProviderKey = "__EventFeatureProvider";
                    private const string ResponseFeatureProviderKey = "__ResponseFeatureProvider";

            """);

        for (var index = 0; index < infos.Length; index++)
            AppendInterceptor(code, infos[index], index);

        code.AppendLine("    }");
        code.AppendLine("    ");
        EmitterSource.AppendDelegateCastUtility(code);
        code.Append('}');

        context.AddSource("MinimalLambda.InvocationHandlers.g.cs", EmitterSource.Finish(code));
    }

    private static void AppendInterceptor(StringBuilder code, MapHandlerMethodInfo call, int index)
    {
        code.AppendLine(
            $$"""
                      {{call.InterceptableLocationAttribute}}
                      internal static ILambdaInvocationBuilder MapHandlerInterceptor{{index}}(
                          this ILambdaInvocationBuilder application,
                          Delegate handler
                      )
                      {
                          var castHandler = Utilities.Cast(handler, {{call.DelegateCastType}});

                          application.Handle(InvocationDelegate);
              """);

        if (call.HasEvent && !call.IsEventTypeStream)
            code.AppendLine(
                $$"""

                              if (!application.Properties.ContainsKey(EventFeatureProviderKey))
                                  application.Properties[EventFeatureProviderKey] = application
                                      .Services.GetRequiredService<IEventFeatureProviderFactory>()
                                      .Create<{{call.EventType}}>();
                  """);

        if (call.HasResponse && !call.IsResponseTypeStream)
            code.AppendLine(
                $$"""

                              if (!application.Properties.ContainsKey(ResponseFeatureProviderKey))
                                  application.Properties[ResponseFeatureProviderKey] = application.
                                      Services.GetRequiredService<IResponseFeatureProviderFactory>()
                                      .Create<{{call.UnwrappedResponseType}}>();
                  """);

        var asyncModifier = call.IsAwaitable ? "async " : "";
        code.AppendLine(
            $$"""

                          return application;

                          {{asyncModifier}}Task InvocationDelegate(ILambdaInvocationContext context)
                          {
              """);

        const string bodyIndent = "                ";
        if (call.HasAnyFromKeyedServices)
            EmitterSource.AppendKeyedServiceGuard(code, bodyIndent);

        var arguments = EmitterSource.AppendParameterAssignments(
            code,
            bodyIndent,
            call.ParameterAssignments.Select(static parameter => parameter.Assignment));
        var responseAssignment = call.HasResponse ? "var response = " : "";
        var awaitOperator = call.IsAwaitable ? "await " : "";
        code.AppendLine(
            $$"""
                              {{responseAssignment}}{{awaitOperator}}castHandler.Invoke({{arguments}});
              """);

        if (call.HasResponse)
            AppendResponse(code, call);

        if (!call.IsAwaitable)
            code.AppendLine("                return Task.CompletedTask;");

        code.AppendLine(
            """
                        }
                    }
            """);
    }

    private static void AppendResponse(StringBuilder code, MapHandlerMethodInfo call)
    {
        if (call.IsResponseTypeStream)
        {
            code.AppendLine(
                "                context.Features.GetRequired<IInvocationDataFeature>().ResponseStream = response;");
            return;
        }

        code.AppendLine(
            $$"""
                              if (context.Features.Get<IResponseFeature>() is not IResponseFeature<{{call.UnwrappedResponseType}}> responseFeature)
                              {
                                  throw new InvalidOperationException($"Response feature for type '{{call.UnwrappedResponseType}}' is not available in the collection.");
                              }
                              responseFeature.SetResponse(response);
              """);
    }
}
