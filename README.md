# BancoTech | Sprint 3

Sistema bancário acadêmico que demonstra uma API REST com autenticação JWT, persistência no MySQL e uma interface web servida pelo próprio ASP.NET Core. O cliente pode criar seu cadastro, entrar, atualizar o perfil, gerenciar contas, movimentar o saldo e consultar o extrato.

[Repositório no GitHub](https://github.com/Mathgb-tech/Projeto_Sprint_WebAPI)

## Tecnologias e organização

C#, .NET 10, ASP.NET Core Web API, Entity Framework Core 9, Pomelo 9, MySqlConnector 2.6.2, MySQL 8.4, Swagger, JWT, HTML, CSS, Bootstrap 5 e JavaScript com Fetch API.

| Pasta | Responsabilidade |
| --- | --- |
| `Controllers` | Rotas HTTP, autorização e respostas da API |
| `DTOs` | Contratos de entrada e saída e validação de campos |
| `Services` | Autenticação, regras bancárias e coordenação das transações |
| `Repositories` | Consultas e persistência com Entity Framework Core |
| `Models`, `Enums` | Entidades e tipos do domínio |
| `Data`, `Migrations` | Mapeamento do banco, migration existente e configuração do Swagger |
| `wwwroot` | Interface de cadastro, login, perfil, contas, movimentações e extrato |

Um `Cliente` possui várias `Contas`. Cada `Conta` pertence a um cliente e possui várias `Transacoes`. Cada transação registra conta, tipo, valor em centavos, taxa em centavos e data em UTC. CPF e e-mail têm índices únicos. O banco armazena apenas o hash da senha.

## Regras de negócio

| Operação | Corrente | Poupança | Empresarial |
| --- | ---: | ---: | ---: |
| Depósito | Isento | Isento | Isento |
| Saque | R$ 2,00 | Isento | R$ 5,00 |

- Saques exigem saldo para o valor e a taxa. Depósitos e saques exigem valor positivo.
- A interface e o Swagger recebem valores em reais no formato brasileiro. Digite `5.000` para R$ 5.000,00 ou `5.000,50` para incluir cinquenta centavos. O ponto de milhares é opcional.
- O banco armazena valores em centavos com `long` e a API devolve centavos como texto para preservar a precisão no navegador.
- O tipo é definido na abertura e permanece fixo. O mesmo cliente pode abrir contas de tipos diferentes, cada uma com saldo próprio.
- O encerramento exige saldo zero. A conta continua na lista como **Inativa** (status `Encerrada` na API), com movimentações e extrato bloqueados. O titular pode reativá-la na lista de contas para voltar a movimentá-la e consultar o histórico.
- A sessão web é encerrada ao clicar em **Sair**, que remove o JWT da aba. O JWT tem validade de 30 minutos. A API usa sessão sem estado e um JWT já emitido expira no horário informado pelo login.

## Configuração local

1. Clone o repositório e selecione a branch ou commit da entrega. Instale o SDK .NET 10, MySQL 8.4 e, para desenvolvimento pela IDE, Visual Studio 2026 com a carga de trabalho **ASP.NET e desenvolvimento Web**.
2. Crie um banco de desenvolvimento vazio no MySQL, por exemplo `bancotech`, e conceda ao usuário de desenvolvimento direitos para aplicar migrations e ler e escrever nesse banco. Para um banco já existente, confira a tabela `__EFMigrationsHistory` e mantenha um backup antes de aplicar mudanças.
3. Na raiz do repositório, configure os segredos do projeto. Substitua os exemplos pelos valores locais. Use uma chave JWT aleatória com pelo menos 32 bytes.

   ```shell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=bancotech;User=USUARIO;Password=SENHA" --project Sprint3
   dotnet user-secrets set "Jwt:Key" "SUBSTITUA_POR_UMA_CHAVE_ALEATORIA" --project Sprint3
   ```

   No PowerShell 7, gere uma chave com `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))`, ou use `openssl rand -base64 48` em um terminal com OpenSSL. Também é possível configurar `ConnectionStrings__DefaultConnection` e `Jwt__Key` como variáveis de ambiente.

4. Em um terminal, defina `ASPNETCORE_ENVIRONMENT=Development` para o EF ler os User Secrets e execute os comandos abaixo. No PowerShell, use `$env:ASPNETCORE_ENVIRONMENT = "Development"`. No Bash, use `export ASPNETCORE_ENVIRONMENT=Development`.

   ```shell
   dotnet tool install --global dotnet-ef --version 9.0.23
   dotnet restore
   dotnet ef database update --project Sprint3
   dotnet build
   ```

5. No Visual Studio, abra `Sprint3.slnx`, escolha o projeto **Sprint3** como projeto de inicialização, selecione o perfil **https** e pressione **F5**. Para executar pelo terminal, use `dotnet dev-certs https --trust` e `dotnet run --project Sprint3 --launch-profile https`.
6. Acesse **https://localhost:7151/** para abrir a interface e **https://localhost:7151/swagger** para testar a API. O perfil **http** utiliza **http://localhost:5168** para testes locais.

## Rotas da interface

- `/` e `/index.html` abrem o login e o cadastro.
- `/painel.html` abre o painel bancário. Em uma janela anônima, acesse esse endereço diretamente. A interface redireciona para o login até que haja uma sessão válida.
- Para verificar a proteção no servidor, execute `GET /api/contas` sem autorizar no Swagger. A resposta esperada é **401 Unauthorized**. O painel só exibe os dados após a API validar o JWT.

## Endpoints

Em rotas protegidas, envie `Authorization: Bearer <token>`. Para abrir uma conta, informe `Corrente`, `Poupanca` ou `Empresarial` no campo `tipo`. Para movimentações, envie `{"valor":"5.000,50"}` para R$ 5.000,50.

| Método | Caminho | Resultado |
| --- | --- | --- |
| POST | `/api/auth/cadastro` | 201. Cadastra o cliente |
| POST | `/api/auth/login` | 200. Retorna JWT, validade e cliente |
| GET | `/api/clientes/me` | 200. Consulta o perfil |
| PUT | `/api/clientes/me` | 200. Atualiza nome, CPF e e-mail |
| GET | `/api/contas` | 200. Lista as contas do titular |
| POST | `/api/contas` | 201. Abre uma conta com saldo zero |
| GET | `/api/contas/{id}` | 200. Consulta tipo, status, saldo e taxa |
| PUT | `/api/contas/{id}/reativacao` | 200. Reativa a conta, sem corpo na requisição |
| DELETE | `/api/contas/{id}` | 204. Encerra uma conta com saldo zero |
| POST | `/api/contas/{id}/depositos` | 200. Deposita e retorna conta e transação |
| POST | `/api/contas/{id}/saques` | 200. Saca e retorna conta e transação |
| GET | `/api/contas/{id}/extrato` | 200. Lista as movimentações da conta ativa. Retorna 409 se a conta estiver inativa |

Erros usam o formato Problem Details. Os casos incluem dados inválidos (400), autenticação ausente ou inválida (401), conta de outro titular (403), recurso inexistente (404), conflito com regras bancárias ou duplicidade (409) e falha interna (500).

### Testes da API no Swagger

1. Abra o Swagger e use **Try it out** em `POST /api/auth/cadastro` para criar um cliente de teste.
2. Execute `POST /api/auth/login` e copie o campo `token` da resposta.
3. Abra **Authorize** e cole o valor do token. Use **Try it out** nas rotas protegidas para testar as operações com a conta do titular.

## Entrega acadêmica

A entrega inclui o código da aplicação, o link do repositório acima e a migration em `Sprint3/Migrations`. Para montar o ZIP do AVA com o commit revisado, execute na raiz:

```shell
git archive --format=zip --output="desafio_backend_sprint3_Nome do Estudante.zip" HEAD
```

Substitua `Nome do Estudante` pelo seu nome e use o espaço de entrega indicado no AVA.
