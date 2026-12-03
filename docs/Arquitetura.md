# Arquitetura do BancoTech

## Fluxo de uma requisição

A interface em `wwwroot` e a API são servidas no mesmo endereço pelo ASP.NET Core. A interface chama a API com Fetch e atualiza a página com as respostas JSON. O mesmo contrato pode ser exercitado pelo Swagger, pelo Postman ou por outro cliente HTTP.

```mermaid
flowchart LR
    Navegador["Navegador · HTML, Bootstrap, Fetch"] -->|HTTP + JSON| Controllers
    Controllers --> Services
    Services --> Repositories
    Repositories --> Contexto["AppDbContext · EF Core"]
    Contexto --> MySQL
```

- **Controllers** recebem a requisição, aplicam autorização quando necessária, chamam o serviço e definem a resposta HTTP.
- **DTOs** descrevem os campos aceitos e devolvidos pela API. As anotações validam presença, tamanho, CPF e e-mail.
- **Services** verificam credenciais, aplicam as regras bancárias e coordenam as operações que precisam ser atômicas.
- **Repositories** concentram as consultas e gravações feitas com EF Core. O `AppDbContext` configura tipos, índices e relacionamentos.
- **Models e Enums** representam os dados e valores de domínio usados na persistência. **Migrations** descrevem o esquema do MySQL.

## Modelagem

```mermaid
erDiagram
    CLIENTE ||--o{ CONTA : possui
    CONTA ||--o{ TRANSACAO : registra

    CLIENTE {
        int Id PK
        string Nome
        string CPF UK
        string Email UK
        string SenhaHash
    }
    CONTA {
        int Id PK
        int ClienteId FK
        long SaldoCentavos
        string Tipo
        string Status
    }
    TRANSACAO {
        int Id PK
        int ContaId FK
        long ValorCentavos
        long TaxaCentavos
        string Tipo
        datetime DataTransacao
    }
```

O tipo e o status são enums em C# e texto no MySQL. O EF mapeia os valores monetários para `BIGINT`. As chaves estrangeiras restringem exclusões que poderiam remover o titular ou a conta de um registro vinculado. O encerramento altera apenas o status da conta. A migration inicial versionada foi preservada.

## Implementação REST

Os caminhos representam recursos. GET lê perfil, conta ou extrato. POST registra um cliente, abre uma conta ou solicita uma movimentação em uma conta. PUT atualiza os campos de perfil ou o tipo da conta ativa. DELETE encerra a conta quando o saldo está zerado e responde 204. As respostas 201 incluem o cabeçalho `Location` para consultar o recurso criado.

Sucessos retornam DTOs. Falhas retornam Problem Details com código e, para erros esperados, orientação sobre o campo ou regra violada. Erros internos são registrados no servidor e recebem um corpo genérico. O saldo e o titular ficam fora do contrato de atualização da conta.

## Autenticação e autorização

O cadastro armazena um hash gerado pelo `PasswordHasher<Cliente>`. Os índices únicos também impedem duplicatas em cadastros simultâneos. O login verifica o hash e gera um JWT assinado com HMAC-SHA256. O token contém o ID no campo `sub`, emissor, público e vencimento. A API valida assinatura, emissor, público e validade em cada requisição protegida. O serviço obtém o titular da identidade autenticada e valida a propriedade em consultas, extratos e alterações.

O navegador guarda o JWT no `sessionStorage` para manter a sessão após recarregar a aba. Sair remove o token e limpa o painel. A validade de um token emitido é de 30 minutos. Os segredos são configurados fora do repositório com User Secrets ou variáveis de ambiente.

## Consistência financeira

Para depositar ou sacar, o serviço inicia uma transação do banco e o repositório lê a conta do titular com `SELECT ... FOR UPDATE`. Assim, uma segunda operação na mesma conta espera a primeira encerrar e lê o saldo atualizado. O serviço calcula o novo saldo, registra a transação e confirma as duas gravações no mesmo commit. Se a operação falhar, descartar a transação reverte as mudanças.

A alteração de tipo e o encerramento também bloqueiam a conta. Isso impede que uma mudança de taxa ou de status aconteça no meio da validação de um saque ou depósito. Saques com saldo insuficiente são rejeitados junto com a taxa correspondente. Na soma do depósito, o serviço verifica o limite antes de atualizar o saldo.

O valor do saque e sua taxa são registrados em campos distintos. Um saque de R$ 50,00 na corrente, por exemplo, grava 5.000 centavos de saque e 200 de taxa, debitando 5.200 centavos do saldo. Os valores em centavos saem como texto decimal e a interface usa `BigInt` para interpretar e formatar reais com precisão.
