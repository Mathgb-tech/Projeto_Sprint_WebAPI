using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Sprint3.Data;
using Sprint3.Models;

namespace Sprint3.Repositories;

public class ContaRepository(AppDbContext db)
{
    public Task<List<Conta>> ListarAsync(int clienteId, CancellationToken ct) =>
        db.Contas.AsNoTracking().Where(conta => conta.ClienteId == clienteId)
            .OrderBy(conta => conta.Id).ToListAsync(ct);

    public Task<Conta?> ObterAsync(int id, CancellationToken ct) =>
        db.Contas.AsNoTracking().SingleOrDefaultAsync(conta => conta.Id == id, ct);

    public async Task<Conta?> BloquearAsync(int id, int clienteId, CancellationToken ct)
    {
        // O bloqueio do InnoDB permanece ativo até a transação do serviço terminar.
        var contas = await db.Contas.FromSql(
            $"""SELECT * FROM `Contas` WHERE `Id` = {id} AND `ClienteId` = {clienteId} FOR UPDATE""")
            .ToListAsync(ct);
        return contas.SingleOrDefault();
    }

    public Task<List<Transacao>> ListarExtratoAsync(int contaId, CancellationToken ct) =>
        db.Transacoes.AsNoTracking().Where(transacao => transacao.ContaId == contaId)
            .OrderByDescending(transacao => transacao.DataTransacao)
            .ThenByDescending(transacao => transacao.Id).ToListAsync(ct);

    public Task<IDbContextTransaction> IniciarTransacaoAsync(CancellationToken ct) =>
        db.Database.BeginTransactionAsync(ct);

    public void Adicionar(Conta conta) => db.Contas.Add(conta);

    public void Registrar(Transacao transacao) => db.Transacoes.Add(transacao);

    public Task SalvarAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
