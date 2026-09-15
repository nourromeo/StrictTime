namespace StrictTime.Exceptions;

/// <summary>
/// Thrown when a DateTime has a different Kind than the receiving type requires.
/// </summary>
public sealed class TimeKindException : StrictTimeException
{
    public TimeKindException(
        DateTimeKind expectedKind,
        DateTimeKind actualKind)
        : base(
            $"Expected DateTimeKind.{expectedKind}, " +
            $"but received DateTimeKind.{actualKind}.")
    {
        ExpectedKind = expectedKind;
        ActualKind = actualKind;
    }

    public DateTimeKind ExpectedKind { get; }

    public DateTimeKind ActualKind { get; }
}
