using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using MinimalLambda.SourceGenerators.Models;

namespace MinimalLambda.SourceGenerators.Emitters;

internal static class DurableHandlerEmitter
{
    internal static void Emit(
        SourceProductionContext context,
        ImmutableArray<DurableMethodInfo> infos)
    {
        if (infos.Length == 0)
            return;

        var sortedInfos = infos
            .OrderBy(static info => info.TreeOrdinal)
            .ThenBy(static info => info.MapCallLocation.TextSpan.Start);
        var code = EmitterSource.StartFile();
        EmitterSource.AppendUsings(
            code,
            includeThreading: false,
            afterTasks: "Amazon.Lambda.DurableExecution");
        EmitterSource.StartClass(code, "GeneratedDurableLambdaInvocationBuilderExtensions");

        var index = 0;
        foreach (var call in sortedInfos)
            AppendInterceptor(code, call, index++);

        code.AppendLine("    }");
        code.AppendLine();
        EmitterSource.AppendDelegateCastUtility(code);
        code.AppendLine("}");

        context.AddSource("MinimalLambda.DurableHandlers.g.cs", EmitterSource.Finish(code));
    }

    private static void AppendInterceptor(StringBuilder code, DurableMethodInfo call, int index)
    {
        var delegateCast = call.HandlerDelegateType is { Length: > 0 } delegateType
            ? $"({delegateType})null!"
            : call.DelegateCastType;
        var outputTypeArgument = call.HasOutput ? $", {call.OutputType}" : "";
        code.AppendLine(
            $$"""
                      {{call.InterceptableLocationAttribute}}
                      internal static ILambdaInvocationBuilder MapDurableHandlerInterceptor{{index}}(
                          this ILambdaInvocationBuilder application,
                          Delegate handler
                      )
                      {
                          var castHandler = Utilities.Cast(handler, {{delegateCast}});

                          application.Handle(InvocationDelegate);

                          return application;

                          async Task InvocationDelegate(ILambdaInvocationContext context)
                          {
                              var invocationData = context.Features.GetRequired<IInvocationDataFeature>();
                              var serializer = context.Serializer;
                              var envelope = serializer.Deserialize<DurableExecutionInvocationInput>(
                                  invocationData.EventStream);
                              var output = await DurableFunction.WrapAsync<{{call.InputType}}{{outputTypeArgument}}>(
                                  (input, durableContext) =>
                                  {
              """);

        const string bodyIndent = "                        ";
        if (call.HasAnyFromKeyedServices)
            EmitterSource.AppendKeyedServiceGuard(code, bodyIndent);

        var arguments = EmitterSource.AppendParameterAssignments(
            code,
            bodyIndent,
            call.ParameterAssignments.Select(static parameter => parameter.Assignment));
        code.AppendLine(
            $$"""
                                      return castHandler.Invoke({{arguments}});
                                  },
                                  envelope,
                                  context).ConfigureAwait(false);

                              invocationData.ResponseStream.SetLength(0L);
                              serializer.Serialize(output, invocationData.ResponseStream);
                              invocationData.ResponseStream.Position = 0L;
                          }
                      }
              """);
    }
}
