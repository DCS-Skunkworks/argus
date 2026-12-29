using System;

namespace Services.Core;

/// <summary>
/// A result object.
/// </summary>
/// <param name="Status">The status of the response</param>
/// <param name="Data">The response data</param>
/// <typeparam name="TStatus">The status type</typeparam>
/// <typeparam name="TData">The data type</typeparam>
public record Result<TStatus, TData>(TStatus Status, TData? Data)
    where TStatus : Enum
{
    internal static Result<TStatus, TData> Fail(TStatus status)
    {
        return new Result<TStatus, TData>(status, default);
    }

    internal static Result<TStatus, TData> Success(TData entity)
    {
        return new Result<TStatus, TData>(default!, entity);
    }
}
