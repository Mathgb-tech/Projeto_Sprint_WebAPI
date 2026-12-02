using Sprint3.Enums;

namespace Sprint3.Models
{
    public class Transacao
    {
        public int Id { get; set; }

        public TipoTransacao Tipo { get; set; }

        public long ValorCentavos { get; set; }

        public long TaxaCentavos { get; set; } = 0;

        public DateTime DataTransacao { get; set; }
            = DateTime.UtcNow;

        public int ContaId { get; set; }

        public Conta Conta { get; set; } = null!;

    }
}
