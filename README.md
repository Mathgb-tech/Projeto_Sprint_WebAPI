# BancoTech | Sprint 3

Sistema bancário acadêmico que demonstra uma API REST com autenticação JWT, persistência no MySQL e uma interface web servida pelo próprio ASP.NET Core. O cliente pode criar seu cadastro, entrar, atualizar o perfil, gerenciar contas, movimentar o saldo e consultar o extrato.

[Repositório no GitHub](https://github.com/Mathgb-tech/Projeto_Sprint_WebAPI) · [Arquitetura](docs/Arquitetura.md) · [Validação e evidências](docs/Validacao.md) · [Coleção Postman](docs/BancoTech.postman_collection.json)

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
- O banco armazena valores em centavos com `long`. A API aceita um inteiro ou texto decimal na entrada e devolve centavos como texto para preservar a precisão no navegador.
- O titular pode alterar o tipo de uma conta ativa. A alteração vale para saques futuros e as taxas já registradas ficam no histórico. O saldo é alterado exclusivamente por movimentações.
- O encerramento exige saldo zero. A conta fica com status `Encerrada` e continua disponível para consulta e extrato.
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

## Endpoints

Em rotas protegidas, envie `Authorization: Bearer <token>`. Para abrir ou alterar uma conta, envie `{"tipo":"Corrente"}`, `"Poupanca"` ou `"Empresarial"` no campo `tipo`. Para movimentações, `{"valorCentavos":"1050"}` representa R$ 10,50.

| Método | Caminho | Resultado |
| --- | --- | --- |
| POST | `/api/auth/cadastro` | 201. Cadastra o cliente |
| POST | `/api/auth/login` | 200. Retorna JWT, validade e cliente |
| GET | `/api/clientes/me` | 200. Consulta o perfil |
| PUT | `/api/clientes/me` | 200. Atualiza nome, CPF e e-mail |
| GET | `/api/contas` | 200. Lista as contas do titular |
| POST | `/api/contas` | 201. Abre uma conta com saldo zero |
| GET | `/api/contas/{id}` | 200. Consulta tipo, status, saldo e taxa |
| PUT | `/api/contas/{id}` | 200. Altera o tipo da conta ativa |
| DELETE | `/api/contas/{id}` | 204. Encerra uma conta com saldo zero |
| POST | `/api/contas/{id}/depositos` | 200. Deposita e retorna conta e transação |
| POST | `/api/contas/{id}/saques` | 200. Saca e retorna conta e transação |
| GET | `/api/contas/{id}/extrato` | 200. Lista as movimentações mais recentes primeiro |

Erros usam o formato Problem Details. Os casos incluem dados inválidos (400), autenticação ausente ou inválida (401), conta de outro titular (403), recurso inexistente (404), conflito com regras bancárias ou duplicidade (409) e falha interna (500).

### Swagger e Postman

No Swagger, execute `POST /api/auth/cadastro` e `POST /api/auth/login`. Copie o campo `token`, abra **Authorize** e cole apenas o valor do token. Teste as operações protegidas com o cadeado habilitado.

No Postman, importe a [coleção](docs/BancoTech.postman_collection.json), ajuste `baseUrl` para o perfil em execução e use o **Collection Runner** em ordem a partir do cadastro. O primeiro item gera dados de teste e o login preenche o token. Use um banco de desenvolvimento, pois a rodada cria clientes, contas e transações de teste. Para repetir a mesma coleção pelo terminal, use:

```shell
npx newman run docs/BancoTech.postman_collection.json --env-var baseUrl=http://localhost:5168
node tests/concorrencia.mjs
```

## Entrega acadêmica

O repositório contém o código da aplicação, a migration em `Sprint3/Migrations`, o [documento de arquitetura](docs/Arquitetura.md), a coleção Postman e [capturas reais](docs/Validacao.md). Para montar o arquivo do AVA a partir do commit revisado, execute na raiz:

```shell
git archive --format=zip --output="desafio_backend_sprint3_Nome do Estudante.zip" HEAD
```

Substitua `Nome do Estudante` pelo seu nome e use o espaço de entrega indicado no AVA. Para obter novas capturas, execute os passos descritos em [Validação e evidências](docs/Validacao.md).
