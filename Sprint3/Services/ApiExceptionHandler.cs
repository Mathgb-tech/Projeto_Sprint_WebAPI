using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Sprint3.Services;

public class ApiException(int status, string mensagem) : Exception(mensagem)
{
    public int Status { get; } = status;
}

public class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(
        HttpContext contexto, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ApiException erro)
            return ValueTask.FromResult(false);

        contexto.Response.StatusCode = erro.Status;
        return problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = new ProblemDetails { Status = erro.Status, Detail = erro.Message }
        });
    }
}
