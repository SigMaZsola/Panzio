namespace Panzio.Services;

public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message, int statusCode)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
