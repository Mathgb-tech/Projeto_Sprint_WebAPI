using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sprint3.Enums;

namespace Sprint3.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class TipoContaDto
{
    [Required, EnumDataType(typeof(TipoConta))]
    public TipoConta? Tipo { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ValorMovimentacaoDto
{
    public const string FormatoReais = @"^(?:[0-9]+|[0-9]{1,3}(?:\.[0-9]{3})+)(?:,[0-9]{1,2})?$";

    [StringLength(26)]
    public string? Valor { get; init; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? ValorCentavos { get; init; }
}

public record ContaDto(int Id, TipoConta Tipo, StatusConta Status, string SaldoCentavos, string TaxaSaqueCentavos);

public record TransacaoDto(int Id, TipoTransacao Tipo, string ValorCentavos, string TaxaCentavos, DateTime DataTransacao);

public record MovimentacaoDto(ContaDto Conta, TransacaoDto Transacao);
