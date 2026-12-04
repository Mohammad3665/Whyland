namespace Whyland.Shared.Results;

/// <summary>Serves as the base class for result types that indicate success or failure and carry an associated error when unsuccessful.</summary>
public abstract class BaseResult
{
    /// <summary>Initializes a new instance of the <see cref="BaseResult"/> class.</summary>
    /// <param name="isSuccess"><c>true</c> if the operation succeeded; otherwise <c>false</c>.</param>
    /// <param name="error">The error associated with the result. Must be <see cref="Errors.Error.None"/> when <paramref name="isSuccess"/> is <c>true</c> and must not be <see cref="Errors.Error.None"/> when <paramref name="isSuccess"/> is <c>false</c>.</param>
    /// <exception cref="ArgumentException">Thrown when the combination of <paramref name="isSuccess"/> and <paramref name="error"/> is invalid.</exception>
    /// <returns>The resulting value.</returns>
    protected BaseResult(bool isSuccess, Errors.Error error)
    {
        if ((isSuccess && error != Errors.Error.None) || (!isSuccess && error == Errors.Error.None))
            throw new ArgumentException("Invalid error.", nameof(error));
        IsSuccess = isSuccess;
        Error = error;
    }

    /// <summary>Indicates whether the operation represented by this result was successful.</summary>
    public virtual bool IsSuccess { get; }

    /// <summary>Indicates whether the operation represented by this result failed. This is the logical negation of <see cref="IsSuccess"/>.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>The error that occurred during the operation when <see cref="IsSuccess"/> is <c>false</c>; otherwise <see cref="Errors.Error.None"/>.</summary>
    public Errors.Error Error { get; }
}
