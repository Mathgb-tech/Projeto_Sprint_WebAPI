using System.ComponentModel.DataAnnotations;

namespace Sprint3.DTOs;

public class DadosClienteDto
{
    [Required, StringLength(120)]
    public string Nome { get; init; } = "";

    [Required, RegularExpression(@"^[0-9]{11}$", ErrorMessage = "O CPF deve conter 11 dígitos.")]
    public string CPF { get; init; } = "";

    [Required, EmailAddress, StringLength(255)]
    public string Email { get; init; } = "";
}

public class CadastroDto : DadosClienteDto
{
    [Required, StringLength(128, MinimumLength = 8)]
    public string Senha { get; init; } = "";

    [Required, Compare(nameof(Senha), ErrorMessage = "A confirmação deve ser igual à senha.")]
    public string ConfirmacaoSenha { get; init; } = "";
}

public class LoginDto
{
    [Required, EmailAddress, StringLength(255)]
    public string Email { get; init; } = "";

    [Required, StringLength(128)]
    public string Senha { get; init; } = "";
}

public record ClienteDto(int Id, string Nome, string CPF, string Email);

public record SessaoDto(string Token, DateTime ExpiraEm, ClienteDto Cliente);
