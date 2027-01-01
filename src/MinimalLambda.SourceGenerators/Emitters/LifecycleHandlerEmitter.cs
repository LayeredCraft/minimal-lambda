using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using MinimalLambda.SourceGenerators.Models;

namespace MinimalLambda.SourceGenerators.Emitters;

internal static class LifecycleHandlerEmitter
{
    internal static void Emit(
        SourceProductionContext context,
        ImmutableArray<LifecycleMethodInfo> infos)
    {
        if (infos.Length == 0)
            return;

        var name = infos[0].MethodType;
        var code = EmitterSource.StartFile();
        EmitterSource.AppendUsings(code);
        EmitterSource.StartClass(code, $"GeneratedLambda{name}Extensions");

        for (var index = 0; index < infos.Length; index++)
        {
            if (index > 0)
                code.AppendLine();

            AppendInterceptor(code, infos[index], index);
        }

        code.AppendLine("    }");
        code.AppendLine();
        EmitterSource.AppendDelegateCastUtility(code);
        code.Append('}');

        context.AddSource($"MinimalLambda.{name}Handlers.g.cs", EmitterSource.Finish(code));
    }

    private static void AppendInterceptor(StringBuilder code, LifecycleMethodInfo call, int index)
    {
        var asyncModifier = call.ShouldAwait ? "async " : "";
        code.AppendLine(
            $$"""
                      {{call.InterceptableLocationAttribute}}
                      internal static {{call.BuilderName}} {{call.MethodType}}Interceptor{{index}}(
                          this {{call.BuilderName}} application,
                          Delegate handler
                      )
                      {
                          var castHandler = Utilities.Cast(handler, {{call.DelegateCastType}});

                          return application.{{call.MethodType}}({{call.MethodType}});

                          {{asyncModifier}}{{call.ReturnType}} {{call.MethodType}}(ILambdaLifecycleContext context)
                          {
              """);

        const string bodyIndent = "                ";
        if (call.HasAnyFromKeyedServices)
            EmitterSource.AppendKeyedServiceGuard(code, bodyIndent);

        var arguments = EmitterSource.AppendParameterAssignments(
            code,
            bodyIndent,
            call.ParameterAssignments.Select(static parameter => parameter.Assignment));
        var awaitOperator = call.ShouldAwait ? "await " : "";
        code.AppendLine(
            $$"""
                              {{call.HandleResponseAssignment}}{{awaitOperator}}castHandler.Invoke({{arguments}});
              """);

        if (call.HandleReturningFromMethod.Length > 0)
            code.AppendLine($"{bodyIndent}{call.HandleReturningFromMethod}");

        code.AppendLine(
            """
                        }
                    }
            """);
    }
}
