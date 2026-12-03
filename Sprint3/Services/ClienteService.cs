using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySqlConnector;
using Sprint3.DTOs;
using Sprint3.Models;
using Sprint3.Repositories;

namespace Sprint3.Services;

public class JwtSettings
{
    public string Key { get; init; } = "";
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));
}

public class ClienteService(ClienteRepository clientes, IPasswordHasher<Cliente> senhas, JwtSettings jwt)
{
    private const string Duplicado = "Já existe um cliente com este CPF ou e-mail.";

    public async Task<ClienteDto> CadastrarAsync(CadastroDto dados, CancellationToken ct)
    {
        var cliente = new Cliente();
        await PreencherAsync(cliente, dados, ct);
        cliente.SenhaHash = senhas.HashPassword(cliente, dados.Senha);
        clientes.Adicionar(cliente);
        await SalvarAsync(ct);
        return ParaDto(cliente);
    }

    public async Task<SessaoDto> EntrarAsync(LoginDto dados, CancellationToken ct)
    {
        var cliente = await clientes.BuscarEmailAsync(NormalizarEmail(dados.Email), ct);
        if (cliente is null || senhas.VerifyHashedPassword(cliente, cliente.SenhaHash, dados.Senha)
            == PasswordVerificationResult.Failed)
            throw new ApiException(StatusCodes.Status401Unauthorized, "E-mail ou senha inválidos.");

        var expiraEm = DateTime.UtcNow.AddMinutes(30);
        var token = new JwtSecurityToken(
            jwt.Issuer,
            jwt.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, cliente.Id.ToString())],
            expires: expiraEm,
            signingCredentials: new SigningCredentials(jwt.SigningKey, SecurityAlgorithms.HmacSha256));

        return new SessaoDto(new JwtSecurityTokenHandler().WriteToken(token), expiraEm, ParaDto(cliente));
    }

    public async Task<ClienteDto> ObterAsync(int id, CancellationToken ct) =>
        ParaDto(await ObterClienteAsync(id, ct));

    public async Task<ClienteDto> AtualizarAsync(int id, DadosClienteDto dados, CancellationToken ct)
    {
        var cliente = await ObterClienteAsync(id, ct);
        await PreencherAsync(cliente, dados, ct);
        await SalvarAsync(ct);
        return ParaDto(cliente);
    }

    private async Task<Cliente> ObterClienteAsync(int id, CancellationToken ct) =>
        await clientes.ObterAsync(id, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Cliente não encontrado.");

    private async Task PreencherAsync(Cliente cliente, DadosClienteDto dados, CancellationToken ct)
    {
        var email = NormalizarEmail(dados.Email);
        if (await clientes.ExisteOutroAsync(dados.CPF, email, cliente.Id, ct))
            throw new ApiException(StatusCodes.Status409Conflict, Duplicado);

        cliente.Nome = dados.Nome.Trim();
        cliente.CPF = dados.CPF;
        cliente.Email = email;
    }

    private async Task SalvarAsync(CancellationToken ct)
    {
        try
        {
            await clientes.SalvarAsync(ct);
        }
        catch (DbUpdateException erro) when (erro.InnerException is MySqlException
            { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            throw new ApiException(StatusCodes.Status409Conflict, Duplicado);
        }
    }

    private static ClienteDto ParaDto(Cliente cliente) =>
        new(cliente.Id, cliente.Nome, cliente.CPF, cliente.Email);

    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
}
