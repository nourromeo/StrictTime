using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace StrictTime.Analyzers;

internal static class DateTimeKindFacts
{
    internal static int? GetKind(IOperation? operation, INamedTypeSymbol dateTime)
    {
        if (operation is null || !SymbolEqualityComparer.Default.Equals(operation.Type, dateTime))
            return null;

        switch (operation)
        {
            case IDefaultValueOperation:
                return 0;
            case IParenthesizedOperation p:
                return GetKind(p.Operand, dateTime);
            case IPropertyReferenceOperation p when p.Property.IsStatic &&
                SymbolEqualityComparer.Default.Equals(p.Property.ContainingType, dateTime):
                return p.Property.Name switch { "UtcNow" => 1, "Now" => 2, "Today" => 2, "UnixEpoch" => 1, "MinValue" => 0, "MaxValue" => 0, _ => null };
            case IFieldReferenceOperation field when field.Field.IsStatic &&
                SymbolEqualityComparer.Default.Equals(field.Field.ContainingType, dateTime):
                return field.Field.Name switch { "UnixEpoch" => 1, "MinValue" => 0, "MaxValue" => 0, _ => null };
            case IObjectCreationOperation creation when creation.Constructor is not null:
                foreach (var parameter in creation.Constructor.Parameters)
                {
                    if (parameter.Type.Name != "DateTimeKind" ||
                        parameter.Type.ContainingNamespace.ToDisplayString() != "System")
                        continue;
                    foreach (var argument in creation.Arguments)
                        if (SymbolEqualityComparer.Default.Equals(argument.Parameter, parameter))
                            return ConstantKind(argument.Value);
                    return null;
                }
                // DateTime constructors without a kind normally produce Unspecified.
                // DateOnly/TimeOnly, ticks and calendar overloads follow this contract.
                return 0;
            case IInvocationOperation invocation when invocation.TargetMethod.Name == "SpecifyKind" &&
                SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, dateTime):
                foreach (var argument in invocation.Arguments)
                    if (argument.Parameter?.Name == "kind")
                        return ConstantKind(argument.Value);
                return null;
            case IInvocationOperation invocation when !invocation.TargetMethod.IsStatic &&
                SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, dateTime):
                switch (invocation.TargetMethod.Name)
                {
                    case "ToUniversalTime": return 1;
                    case "ToLocalTime": return 2;
                    case "Add": case "AddDays": case "AddHours": case "AddMinutes":
                    case "AddSeconds": case "AddMilliseconds": case "AddMicroseconds":
                    case "AddTicks": case "AddMonths": case "AddYears": case "Subtract":
                        return GetKind(invocation.Instance, dateTime);
                    default: return null;
                }
            case IPropertyReferenceOperation p when p.Property.Name == "Date" &&
                SymbolEqualityComparer.Default.Equals(p.Property.ContainingType, dateTime):
                return GetKind(p.Instance, dateTime);
            default:
                return null;
        }
    }

    private static int? ConstantKind(IOperation value) =>
        value.ConstantValue.HasValue && value.ConstantValue.Value is int kind &&
        kind >= 0 && kind <= 2 ? kind : null;
}
