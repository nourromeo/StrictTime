namespace StrictTime;

/// <summary>Specifies how an ambiguous local clock time is resolved.</summary>
public enum AmbiguousTimeResolution
{
    /// <summary>Reject the ambiguous time.</summary>
    Reject = 0,
    /// <summary>Select the earlier UTC instant.</summary>
    Earlier = 1,
    /// <summary>Select the later UTC instant.</summary>
    Later = 2
}
