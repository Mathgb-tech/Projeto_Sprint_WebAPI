using System.Globalization;
using System.Text.RegularExpressions;
using Sprint3.DTOs;
using Sprint3.Enums;
using Sprint3.Models;
using Sprint3.Repositories;

namespace Sprint3.Services;

public class ContaService(ContaRepository contas)
{
    public async Task<IReadOnlyList<ContaDto>> ListarAsync(int clienteId, CancellationToken ct) =>
        (await contas.ListarAsync(clienteId, ct)).Select(ParaDto).ToList();

    public async Task<ContaDto> ConsultarAsync(int id, int clienteId, CancellationToken ct) =>
        ParaDto(VerificarProprietario(await contas.ObterAsync(id, ct), clienteId));

    public async Task<ContaDto> AbrirAsync(int clienteId, TipoConta tipo, CancellationToken ct)
    {
        var conta = new Conta { ClienteId = clienteId, Tipo = tipo };
        contas.Adicionar(conta);
        await contas.SalvarAsync(ct);
        return ParaDto(conta);
    }

    public async Task<ContaDto> ReativarAsync(int id, int clienteId, CancellationToken ct)
    {
        await using var transacao = await contas.IniciarTransacaoAsync(ct);
        var conta = await ObterComBloqueioAsync(id, clienteId, ct);
        conta.Status = StatusConta.Ativa;
        await contas.SalvarAsync(ct);
        await transacao.CommitAsync(ct);
        return ParaDto(conta);
    }

    public async Task EncerrarAsync(int id, int clienteId, CancellationToken ct)
    {
        await using var transacao = await contas.IniciarTransacaoAsync(ct);
        var conta = await ObterComBloqueioAsync(id, clienteId, ct);
        ExigirContaAtiva(conta);
        if (conta.SaldoCentavos != 0)
            throw new ApiException(StatusCodes.Status409Conflict, "Zere o saldo antes de encerrar a conta.");

        conta.Status = StatusConta.Encerrada;
        await contas.SalvarAsync(ct);
        await transacao.CommitAsync(ct);
    }

    public async Task<MovimentacaoDto> MovimentarAsync(
        int id, int clienteId, TipoTransacao tipo, ValorMovimentacaoDto dados, CancellationToken ct)
    {
        var valor = LerValorCentavos(dados);
        if (valor <= 0)
            throw new ApiException(StatusCodes.Status400BadRequest, "Informe um valor maior que zero.");

        await using var transacao = await contas.IniciarTransacaoAsync(ct);
        var conta = await ObterComBloqueioAsync(id, clienteId, ct);
        ExigirContaAtiva(conta);
        var taxa = tipo == TipoTransacao.Saque ? TaxaSaque(conta.Tipo) : 0;
        var saldo = conta.SaldoCentavos;

        if (tipo == TipoTransacao.Saque)
        {
            if (saldo < taxa || valor > saldo - taxa)
                throw new ApiException(StatusCodes.Status409Conflict, "Saldo insuficiente para o saque e a taxa.");

            conta.SaldoCentavos = saldo - valor - taxa;
        }
        else
        {
            if (valor > long.MaxValue - saldo)
                throw new ApiException(StatusCodes.Status400BadRequest, "O depósito excede o limite de saldo.");

            conta.SaldoCentavos = saldo + valor;
        }

        var movimento = new Transacao
        {
            ContaId = id,
            Tipo = tipo,
            ValorCentavos = valor,
            TaxaCentavos = taxa
        };
        contas.Registrar(movimento);
        await contas.SalvarAsync(ct);
        await transacao.CommitAsync(ct);
        return new MovimentacaoDto(ParaDto(conta), ParaDto(movimento));
    }

    private static long LerValorCentavos(ValorMovimentacaoDto dados)
    {
        if (dados.Valor is null)
            return dados.ValorCentavos
                ?? throw new ApiException(StatusCodes.Status400BadRequest, "Informe o valor em reais.");

        if (dados.ValorCentavos.HasValue)
            throw new ApiException(StatusCodes.Status400BadRequest, "Envie apenas um campo de valor.");

        var texto = dados.Valor.Trim();
        if (!Regex.IsMatch(texto, ValorMovimentacaoDto.FormatoReais))
            throw new ApiException(StatusCodes.Status400BadRequest, "Use ponto para separar milhares e vírgula para até duas casas decimais. Exemplo: 5.000,50.");

        var partes = texto.Replace(".", "").Split(',');
        var fracao = partes.Length == 2 ? partes[1].PadRight(2, '0') : "00";
        if (!long.TryParse(partes[0] + fracao, NumberStyles.None, CultureInfo.InvariantCulture, out var valor))
            throw new ApiException(StatusCodes.Status400BadRequest, "O valor excede o limite permitido.");

        return valor;
    }

    public async Task<IReadOnlyList<TransacaoDto>> ExtratoAsync(int id, int clienteId, CancellationToken ct)
    {
        await using var transacao = await contas.IniciarTransacaoAsync(ct);
        var conta = await ObterComBloqueioAsync(id, clienteId, ct);
        ExigirContaAtiva(conta);

        var extrato = await contas.ListarExtratoAsync(id, ct);
        await transacao.CommitAsync(ct);
        return extrato.Select(ParaDto).ToList();
    }

    private async Task<Conta> ObterComBloqueioAsync(int id, int clienteId, CancellationToken ct)
    {
        var conta = await contas.BloquearAsync(id, clienteId, ct);
        if (conta is null)
        {
            VerificarProprietario(await contas.ObterAsync(id, ct), clienteId);
            throw new ApiException(StatusCodes.Status404NotFound, "Conta não encontrada.");
        }

        return conta;
    }

    private static void ExigirContaAtiva(Conta conta)
    {
        if (conta.Status != StatusConta.Ativa)
            throw new ApiException(StatusCodes.Status409Conflict, "A conta está inativa. Reative-a para continuar.");
    }

    private static Conta VerificarProprietario(Conta? conta, int clienteId)
    {
        if (conta is null)
            throw new ApiException(StatusCodes.Status404NotFound, "Conta não encontrada.");

        if (conta.ClienteId != clienteId)
            throw new ApiException(StatusCodes.Status403Forbidden, "Você não tem acesso a esta conta.");

        return conta;
    }

    private static long TaxaSaque(TipoConta tipo) => tipo switch
    {
        TipoConta.Corrente => 200,
        TipoConta.Empresarial => 500,
        TipoConta.Poupanca => 0,
        _ => throw new InvalidOperationException("Tipo de conta desconhecido.")
    };

    private static string Centavos(long valor) => valor.ToString(CultureInfo.InvariantCulture);

    private static ContaDto ParaDto(Conta conta) =>
        new(conta.Id, conta.Tipo, conta.Status, Centavos(conta.SaldoCentavos), Centavos(TaxaSaque(conta.Tipo)));

    private static TransacaoDto ParaDto(Transacao movimento) =>
        new(movimento.Id, movimento.Tipo, Centavos(movimento.ValorCentavos),
            Centavos(movimento.TaxaCentavos), DateTime.SpecifyKind(movimento.DataTransacao, DateTimeKind.Utc));
}
