namespace MediCare.Services.Common;


public class ServiceResult
{
    public bool Succeeded { get; }
    public string? Error { get; }

    protected ServiceResult(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static ServiceResult Ok() => new(true, null);
    public static ServiceResult Fail(string error) => new(false, error);
}

/// <summary>Same as ServiceResult but carries a value on success (e.g. the new appointment Id).</summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; }

    private ServiceResult(bool succeeded, string? error, T? data) : base(succeeded, error)
    {
        Data = data;
    }

    public static ServiceResult<T> Ok(T data) => new(true, null, data);
    public new static ServiceResult<T> Fail(string error) => new(false, error, default);
}
