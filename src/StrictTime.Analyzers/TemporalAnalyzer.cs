using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.FlowAnalysis;
using StrictTime.Analyzers.Analysis;

namespace StrictTime.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TemporalAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor UnsafeUtc = new(
        "ST001", "Unspecified time converted to UTC",
        "Converting an unspecified DateTime to UTC assumes the machine's local time zone",
        "TemporalSafety", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor UnsafeLocal = new(
        "ST002", "Unspecified time converted to local time",
        "Converting an unspecified DateTime to local time assumes the input is UTC",
        "TemporalSafety", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor MixedComparison = new(
        "ST003", "Mixed temporal comparison",
        "DateTime comparison does not normalize UTC and local operands to the same instant",
        "TemporalSafety", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(UnsafeUtc, UnsafeLocal, MixedComparison);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var dateTime = start.Compilation.GetTypeByMetadataName("System.DateTime");
            if (dateTime is null) return;
            var summaries = new TemporalMethodSummary(start.Compilation, dateTime);
            start.RegisterOperationBlockAction(c =>
            {
                foreach (var root in c.OperationBlocks)
                {
                    ControlFlowGraph? graph = root switch
                    {
                        IMethodBodyOperation body => ControlFlowGraph.Create(body, c.CancellationToken),
                        IBlockOperation block when block.Parent is IMethodBodyOperation methodBody =>
                            ControlFlowGraph.Create(methodBody, c.CancellationToken),
                        IBlockOperation block when block.Parent is null =>
                            ControlFlowGraph.Create(block, c.CancellationToken),
                        _ => null
                    };
                    if (graph is null) continue;
                    TemporalControlFlow.TryAnalyze(graph, dateTime, c.CancellationToken, op => summaries.Infer(op, c.CancellationToken), (operation, state) =>
                    {
                        if (operation is IInvocationOperation invocation &&
                            invocation.Instance is ILocalReferenceOperation &&
                            !invocation.TargetMethod.IsStatic && invocation.TargetMethod.Parameters.Length == 0 &&
                            SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, dateTime) &&
                            TemporalStateFacts.IsProvenUnspecified(TemporalControlFlow.Evaluate(invocation.Instance, state, dateTime, op => summaries.Infer(op, c.CancellationToken))))
                        {
                            var rule = invocation.TargetMethod.Name == "ToUniversalTime" ? UnsafeUtc :
                                invocation.TargetMethod.Name == "ToLocalTime" ? UnsafeLocal : null;
                            if (rule is not null) c.ReportDiagnostic(Diagnostic.Create(rule, invocation.Syntax.GetLocation()));
                        }
                        if (operation is IBinaryOperation binary &&
                            (binary.LeftOperand is ILocalReferenceOperation || binary.RightOperand is ILocalReferenceOperation) &&
                            binary.OperatorMethod is not null &&
                            SymbolEqualityComparer.Default.Equals(binary.OperatorMethod.ContainingType, dateTime) &&
                            IsComparison(binary.OperatorKind) &&
                            TemporalStateFacts.IsProvenMixedComparison(
                                TemporalControlFlow.Evaluate(binary.LeftOperand, state, dateTime, op => summaries.Infer(op, c.CancellationToken)),
                                TemporalControlFlow.Evaluate(binary.RightOperand, state, dateTime, op => summaries.Infer(op, c.CancellationToken))))
                            c.ReportDiagnostic(Diagnostic.Create(MixedComparison, binary.Syntax.GetLocation()));
                    });
                }
            });
            start.RegisterOperationAction(c => AnalyzeInvocation(c, dateTime, summaries), OperationKind.Invocation);
            start.RegisterOperationAction(c => AnalyzeComparison(c, dateTime, summaries), OperationKind.BinaryOperator);
        });
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, INamedTypeSymbol dateTime, TemporalMethodSummary summaries)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (method.IsStatic || method.Parameters.Length != 0 ||
            !SymbolEqualityComparer.Default.Equals(method.ContainingType, dateTime))
            return;

        var rule = method.Name switch
        {
            "ToUniversalTime" => UnsafeUtc,
            "ToLocalTime" => UnsafeLocal,
            _ => null
        };
        if (rule is not null && TemporalStateFacts.IsProvenUnspecified(summaries.Infer(invocation.Instance, context.CancellationToken)))
            context.ReportDiagnostic(Diagnostic.Create(rule, invocation.Syntax.GetLocation()));
    }

    private static bool IsComparison(BinaryOperatorKind kind) =>
        kind == BinaryOperatorKind.Equals || kind == BinaryOperatorKind.NotEquals ||
        kind == BinaryOperatorKind.LessThan || kind == BinaryOperatorKind.LessThanOrEqual ||
        kind == BinaryOperatorKind.GreaterThan || kind == BinaryOperatorKind.GreaterThanOrEqual;

    private static void AnalyzeComparison(OperationAnalysisContext context, INamedTypeSymbol dateTime, TemporalMethodSummary summaries)
    {
        var binary = (IBinaryOperation)context.Operation;
        if (binary.OperatorMethod is null ||
            !SymbolEqualityComparer.Default.Equals(binary.OperatorMethod.ContainingType, dateTime))
            return;

        switch (binary.OperatorKind)
        {
            case BinaryOperatorKind.Equals:
            case BinaryOperatorKind.NotEquals:
            case BinaryOperatorKind.LessThan:
            case BinaryOperatorKind.LessThanOrEqual:
            case BinaryOperatorKind.GreaterThan:
            case BinaryOperatorKind.GreaterThanOrEqual:
                break;
            default:
                return;
        }

        var left = summaries.Infer(binary.LeftOperand, context.CancellationToken);
        var right = summaries.Infer(binary.RightOperand, context.CancellationToken);
        if (TemporalStateFacts.IsProvenMixedComparison(left, right))
            context.ReportDiagnostic(Diagnostic.Create(MixedComparison, binary.Syntax.GetLocation()));
    }
}
