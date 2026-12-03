using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint3.DTOs;
using Sprint3.Enums;
using Sprint3.Services;

namespace Sprint3.Controllers;

[ApiController]
[Authorize]
[Route("api/contas")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ContasController(ContaService contas) : ControllerBase
{
    private int ClienteId => int.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    [HttpGet]
    public Task<IReadOnlyList<ContaDto>> Listar(CancellationToken ct) => contas.ListarAsync(ClienteId, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<ContaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    public Task<ContaDto> Consultar(int id, CancellationToken ct) => contas.ConsultarAsync(id, ClienteId, ct);

    [HttpPost]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<ContaDto>> Abrir(TipoContaDto dados, CancellationToken ct)
    {
        var conta = await contas.AbrirAsync(ClienteId, dados.Tipo!.Value, ct);
        return CreatedAtAction(nameof(Consultar), new { id = conta.Id }, conta);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<ContaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<ContaDto> Atualizar(int id, TipoContaDto dados, CancellationToken ct) =>
        contas.AtualizarAsync(id, ClienteId, dados.Tipo!.Value, ct);

    [HttpDelete("{id:int}")]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Encerrar(int id, CancellationToken ct)
    {
        await contas.EncerrarAsync(id, ClienteId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/depositos")]
    [ProducesResponseType<MovimentacaoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<MovimentacaoDto> Depositar(int id, ValorMovimentacaoDto dados, CancellationToken ct) =>
        contas.MovimentarAsync(id, ClienteId, TipoTransacao.Deposito, dados.ValorCentavos, ct);

    [HttpPost("{id:int}/saques")]
    [ProducesResponseType<MovimentacaoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<MovimentacaoDto> Sacar(int id, ValorMovimentacaoDto dados, CancellationToken ct) =>
        contas.MovimentarAsync(id, ClienteId, TipoTransacao.Saque, dados.ValorCentavos, ct);

    [HttpGet("{id:int}/extrato")]
    [ProducesResponseType<IReadOnlyList<TransacaoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    public Task<IReadOnlyList<TransacaoDto>> Extrato(int id, CancellationToken ct) =>
        contas.ExtratoAsync(id, ClienteId, ct);
}
