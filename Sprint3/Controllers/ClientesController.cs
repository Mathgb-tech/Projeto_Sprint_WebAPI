using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint3.DTOs;
using Sprint3.Services;

namespace Sprint3.Controllers;

[ApiController]
[Authorize]
[Route("api/clientes/me")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ClientesController(ClienteService clientes) : ControllerBase
{
    private int ClienteId => int.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    [HttpGet]
    [ProducesResponseType<ClienteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(404)]
    public Task<ClienteDto> Perfil(CancellationToken ct) => clientes.ObterAsync(ClienteId, ct);

    [HttpPut]
    [ProducesResponseType<ClienteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    public Task<ClienteDto> Atualizar(DadosClienteDto dados, CancellationToken ct) =>
        clientes.AtualizarAsync(ClienteId, dados, ct);
}
