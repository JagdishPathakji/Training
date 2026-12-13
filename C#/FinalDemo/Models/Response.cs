namespace FinalDemo.Models;

public class Response<T>
{
    public bool IsError { get; set; }
    
    public string? Message { get; set; }

    public T? Data { get; set; }

    public static Response<T> Success(T objData)
    {
        return new Response<T>
        {
            IsError = false,
            Data = objData,
            Message = null
        };
    }

    public static Response<T> Error(string strMessage)
    {
        return new Response<T>
        {
            IsError = true,
            Message = strMessage,
            Data = default
        };
    }
}