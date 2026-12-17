namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// A value a Data Matrix symbol cannot carry.
/// </summary>
/// <remarks>
/// <para>
/// An <see cref="ArgumentException"/>, so existing catch blocks keep working, but its
/// <see cref="Message"/> is exactly the sentence it was given, with no parameter-name suffix. That
/// suffix comes from a framework resource that WebAssembly trimming can strip, leaving a resource
/// key on the page instead of a sentence.
/// </para>
/// <para>
/// <see cref="Error"/> and <see cref="Arguments"/> say the same thing in a form a program can read,
/// so a component can show its own translated sentence instead of the English <see cref="Message"/>.
/// </para>
/// </remarks>
public sealed class DataMatrixFormatException : ArgumentException
{
    /// <summary>The encoder's argument, which every error is about.</summary>
    private static readonly string ValueParameter = "value";

    private readonly string text;

    /// <summary>Creates the exception with the reason it was thrown.</summary>
    /// <param name="message">What is wrong, as a sentence to show someone.</param>
    /// <param name="paramName">The argument at fault.</param>
    /// <param name="error">What is wrong, for a program to read.</param>
    /// <param name="arguments">The values the message was formatted with.</param>
    internal DataMatrixFormatException(string message, string? paramName, DataMatrixFormatError error, params object[] arguments)
        : base(message, paramName)
    {
        text = message;
        Error = error;
        Arguments = arguments;
    }

    /// <summary>Creates the exception with a message and the argument at fault.</summary>
    /// <param name="message">What is wrong, as a sentence to show someone.</param>
    /// <param name="paramName">The argument at fault.</param>
    public DataMatrixFormatException(string message, string? paramName)
        : base(message, paramName)
    {
        text = message;
    }

    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">What is wrong, as a sentence to show someone.</param>
    public DataMatrixFormatException(string message)
        : base(message)
    {
        text = message;
    }

    /// <summary>Creates the exception with the default message.</summary>
    public DataMatrixFormatException()
    {
        text = base.Message;
    }

    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    /// <param name="message">What is wrong, as a sentence to show someone.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public DataMatrixFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
        text = message;
    }

    /// <summary>Creates the exception for a problem with the value being encoded.</summary>
    internal static DataMatrixFormatException ForValue(string message, DataMatrixFormatError error, params object[] arguments) =>
        new(message, ValueParameter, error, arguments);

    /// <summary>Gets what is wrong, for a program to read.</summary>
    public DataMatrixFormatError Error { get; }

    /// <summary>Gets the values the message was built from, in the order <see cref="Error"/> lists them.</summary>
    public IReadOnlyList<object> Arguments { get; } = [];

    /// <summary>Gets the message, exactly as given.</summary>
    public override string Message => text;
}
