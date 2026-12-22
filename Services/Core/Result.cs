using System;

namespace Services.Core;

public record Result<TStatus, TData>(TStatus Status, TData? Data)
    where TStatus : Enum
{
    public static Result<TStatus, TData> Fail(TStatus status)
    {
        return new Result<TStatus, TData>(status, default);
    }

    public static Result<TStatus, TData> Success(TData entity)
    {
        return new Result<TStatus, TData>(default!, entity);
    }
}
