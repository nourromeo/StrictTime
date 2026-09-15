namespace StrictTime.Exceptions;

/// <summary>
/// Base exception for validation errors raised by StrictTime.
/// </summary>
public abstract class StrictTimeException : Exception
{
    protected StrictTimeException(string message)
        : base(message)
    {
    }

    protected StrictTimeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
