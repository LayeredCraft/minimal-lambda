using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using MinimalLambda.SourceGenerators.Models;

namespace MinimalLambda.SourceGenerators.Emitters;

internal static class MiddlewareClassEmitter
{
    internal static void Emit(
        SourceProductionContext context,
        ImmutableArray<UseMiddlewareTInfo> infos)
    {
        if (infos.Length == 0)
            return;

        var code = EmitterSource.StartFile();
        EmitterSource.AppendUsings(code);
        EmitterSource.StartClass(code, "UseMiddlewareExtensions");

        for (var index = 0; index < infos.Length; index++)
        {
            var call = infos[index];
            if (call.ClassInfo is not { } middleware)
                continue;

            if (index > 0)
                code.AppendLine();

            var resolverName = $"{middleware.ShortName}Resolver{index}";
            AppendInterceptor(code, call, middleware, resolverName, index);
            AppendResolver(code, middleware, resolverName);
        }

        code.AppendLine("    }");
        code.Append('}');

        context.AddSource("MinimalLambda.UseMiddleware.g.cs", EmitterSource.Finish(code));
    }

    private static void AppendInterceptor(
        StringBuilder code,
        UseMiddlewareTInfo call,
        MiddlewareClassInfo middleware,
        string resolverName,
        int index)
    {
        code.AppendLine(
            $$"""
                      {{call.InterceptableLocationAttribute}}
                      internal static ILambdaInvocationBuilder UseMiddleware{{index}}<T>(
                          this ILambdaInvocationBuilder builder,
                          params object[] args
                      )
                          where T : ILambdaMiddleware
                      {
                          var resolver = new {{resolverName}}(args);

                          builder.Use(next =>
                          {
              """);

        if (middleware.ImplementsAsyncDisposable || middleware.ImplementsDisposable)
        {
            var dispose = middleware.ImplementsAsyncDisposable ? "await using" : "using";
            code.AppendLine(
                $$"""
                                  return async context =>
                                  {
                                      {{dispose}} var middleware = resolver.Create(context);
                                      await middleware.InvokeAsync(context, next);
                                  };
                  """);
        }
        else
        {
            code.AppendLine(
                """
                                return context =>
                                {
                                    return resolver.Create(context).InvokeAsync(context, next);
                                };
                """);
        }

        code.AppendLine(
            """
                        });

                        return builder;
                    }

            """);
    }

    private static void AppendResolver(
        StringBuilder code,
        MiddlewareClassInfo middleware,
        string resolverName)
    {
        var parameters = middleware.ParameterInfos;
        var needsCache = parameters.Count > 0 && !middleware.AllParametersFromServices;

        code.AppendLine(
            $$"""
                      private class {{resolverName}}
                      {
              """);

        if (needsCache)
            code.AppendLine(
                """
                            private const int NotCached = -1;
                            private const int FromServices = -2;
                            private bool _cacheBuilt = false;
                """);

        code.AppendLine("            private readonly object[] _args;");
        code.AppendLine();

        if (needsCache)
        {
            for (var index = 0; index < parameters.Count; index++)
            {
                var parameter = parameters[index];
                if (!parameter.FromServices)
                    code.AppendLine(
                        $"            private int _cache{index} = NotCached; // {parameter.GloballyQualifiedType}");
            }

            code.AppendLine();
        }

        code.AppendLine(
            $$"""
                          internal {{resolverName}}(object[] args) => _args = args;

                          internal {{middleware.GloballyQualifiedName}} Create(ILambdaInvocationContext context)
                          {
              """);

        if (needsCache)
            code.AppendLine(
                """
                                if (!_cacheBuilt)
                                    BuildResolutionCache();

                """);

        for (var index = 0; index < parameters.Count; index++)
            AppendParameterResolution(code, parameters[index], index);

        var arguments = EmitterSource.ArgumentList(parameters.Count);
        code.AppendLine(
            $$"""
                              return new {{middleware.GloballyQualifiedName}}({{arguments}});
                          }
              """);

        if (needsCache)
            AppendResolutionCache(code, middleware);

        code.AppendLine("        }");
    }

    private static void AppendParameterResolution(
        StringBuilder code,
        MiddlewareParameterInfo parameter,
        int index)
    {
        if (parameter.FromServices)
        {
            code.AppendLine(
                $"                var arg{index} = {parameter.FromServicesAssignment};");
        }
        else
        {
            var fallback = parameter.FromArguments
                ? $"""throw new InvalidOperationException("Parameter '{parameter.Name}' of type '{parameter.GloballyQualifiedType}' must be provided in args")"""
                : parameter.FromServicesAssignment;
            code.AppendLine(
                $$"""
                                  var arg{{index}} =
                                      _cache{{index}} >= 0
                                          ? ({{parameter.GloballyQualifiedType}})_args[_cache{{index}}]
                                          : {{fallback}};
                  """);
        }

        code.AppendLine();
    }

    private static void AppendResolutionCache(StringBuilder code, MiddlewareClassInfo middleware)
    {
        var parameters = middleware.ParameterInfos;
        code.AppendLine(
            """

                        private void BuildResolutionCache()
                        {
            """);

        for (var index = 0; index < parameters.Count; index++)
            if (!parameters[index].FromServices)
                code.AppendLine($"                _cache{index} = FromServices;");

        code.AppendLine(
            """

                            for (var i = 0; i < _args.Length; i++)
                            {
                                var arg = _args[i];
                                if (arg is null)
                                    continue;

                                switch (arg)
                                {
            """);

        for (var index = 0; index < parameters.Count; index++)
        {
            var parameter = parameters[index];
            if (!parameter.FromServices)
                code.AppendLine(
                    $$"""
                                              case {{parameter.GloballyQualifiedNotNullableType}} when _cache{{index}} == FromServices:
                                                  _cache{{index}} = i;
                                                  break;
                      """);
        }

        code.AppendLine(
            """
                                }
                            }
                            _cacheBuilt = true;
                        }
            """);
    }
}
