namespace PCF.API.Exceptions;

public class AppException(object message, int statusCode = StatusCodes.Status400BadRequest)
    : Exception(message.ToString())
{
    public int StatusCode { get; } = statusCode;
    public object MessageObject { get; } = message;
}