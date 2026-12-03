using Microsoft.EntityFrameworkCore;
using Sprint3.Data;
using Sprint3.Models;

namespace Sprint3.Repositories;

public class ClienteRepository(AppDbContext db)
{
    public Task<Cliente?> ObterAsync(int id, CancellationToken ct) =>
        db.Clientes.SingleOrDefaultAsync(cliente => cliente.Id == id, ct);

    public Task<Cliente?> BuscarEmailAsync(string email, CancellationToken ct) =>
        db.Clientes.SingleOrDefaultAsync(cliente => cliente.Email == email, ct);

    public Task<bool> ExisteOutroAsync(string cpf, string email, int id, CancellationToken ct) =>
        db.Clientes.AnyAsync(cliente => cliente.Id != id && (cliente.CPF == cpf || cliente.Email == email), ct);

    public void Adicionar(Cliente cliente) => db.Clientes.Add(cliente);

    public Task SalvarAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
