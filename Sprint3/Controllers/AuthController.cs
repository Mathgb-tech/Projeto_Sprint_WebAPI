using Microsoft.AspNetCore.Mvc;
using Sprint3.DTOs;
using Sprint3.Services;

namespace Sprint3.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(ClienteService clientes) : ControllerBase
{
    [HttpPost("cadastro")]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<ClienteDto>> Cadastrar(CadastroDto dados, CancellationToken ct)
    {
        var cliente = await clientes.CadastrarAsync(dados, ct);
        return CreatedAtAction(nameof(ClientesController.Perfil), "Clientes", null, cliente);
    }

    [HttpPost("login")]
    [ProducesResponseType<SessaoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    public Task<SessaoDto> Entrar(LoginDto dados, CancellationToken ct) => clientes.EntrarAsync(dados, ct);
}
