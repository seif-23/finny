namespace FinnyApp.BLL.Models;

public class ServiceResult<T>
{
    public bool Succeeded { get; private set; }
    public T? Data { get; private set; }
    public string? Error { get; private set; }

    public static ServiceResult<T> Success(T data)
    {
        return new ServiceResult<T> { Succeeded = true, Data = data };
    }

    public static ServiceResult<T> Failure(string error)
    {
        return new ServiceResult<T> { Error = error };
    }
}
