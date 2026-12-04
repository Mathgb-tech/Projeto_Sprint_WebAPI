using Sprint3.Enums;

namespace Sprint3.Models
{
    public class Conta
    {
        public int Id { get; set; }

        public long SaldoCentavos { get; set; } = 0;

        public TipoConta Tipo { get; init; }

        public StatusConta Status { get; set; }
            = StatusConta.Ativa;

        public int ClienteId { get; set; }

        public Cliente Cliente { get; set; } = null!;

        public ICollection<Transacao> Transacoes { get; set; }
            = new List<Transacao>();
    }
}
