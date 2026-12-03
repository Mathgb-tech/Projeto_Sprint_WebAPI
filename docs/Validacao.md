# Validação da Sprint 3

A aplicação foi validada no ambiente Cloud com SDK .NET 10, MySQL 8.4, Newman e Chromium. Os dados exibidos nas capturas foram cadastrados e movimentados pela aplicação durante a verificação.

| Critério do desafio | Verificação realizada |
| --- | --- |
| Estrutura em camadas e contratos | Controllers, DTOs, Services, Repositories, Data, Models e Enums integrados em um projeto compilado |
| CRUD e integração web | GET, POST, PUT e DELETE exercitados com a coleção e via Chromium. O encerramento com saldo retornou conflito e a conta sem saldo foi encerrada |
| EF Core e persistência | Migration inicial aplicada no MySQL 8.4. O EF informou que não há mudanças pendentes no modelo. A consulta autenticada após reiniciar a aplicação retornou as mesmas contas |
| Autenticação e acesso | Login válido e inválido, JWT ausente e inválido e acesso à conta e ao extrato de outro cliente verificados |
| Validação e regras bancárias | CPF e e-mail duplicados, valor zero, negativo e acima do limite, saque insuficiente e taxas dos três tipos verificados |
| Atomicidade e concorrência | 12 depósitos paralelos somaram R$ 12,00. Com seis pedidos de saque de R$ 4,00 mais R$ 2,00 de taxa, dois passaram, quatro retornaram 409 e o saldo final foi zero. O extrato reteve as 14 operações bem-sucedidas |
| Encerramento concorrente | A corrida entre depósito e encerramento manteve status, saldo e extrato coerentes |
| Documentação e ferramentas | O Swagger documentou as rotas e exibiu a autorização Bearer. A coleção passou no Newman com 38 requisições e 76 verificações |
| Interface responsiva | Cadastro, login, perfil, contas, depósito, saque, atualização de saldo, extrato, recarga e logout verificados no Chromium. O painel foi conferido também a 390 px de largura |
| Falha interna | Em uma instância isolada com o banco indisponível, a API retornou 500 com Problem Details genérico |
| Dependências | Restauração e build concluídos sem avisos ou erros. A auditoria do NuGet não apontou vulnerabilidades nas fontes consultadas |

## Capturas

1. [Painel e extrato no desktop](evidencias/01-painel-e-extrato.png). Um depósito de R$ 250,00 e um saque de R$ 50,00 com taxa de R$ 2,00 resultaram em R$ 198,00.
2. [Painel em largura móvel](evidencias/02-painel-mobile.png).
3. [Tela de login](evidencias/03-login.png).
4. [Autorização JWT no Swagger](evidencias/04-swagger-jwt.png).

## Reprodução para apresentação

1. Execute a aplicação e abra a página inicial. Cadastre um cliente de teste e entre com ele.
2. Abra uma conta corrente. Deposite R$ 250,00, saque R$ 50,00 e capture o painel com o saldo de R$ 198,00 e o extrato.
3. Tente encerrar a conta com saldo para mostrar a validação. Abra uma segunda conta e encerre-a com saldo zero.
4. Abra o Swagger e mostre **Authorize**. Rode a coleção no Postman e capture o resumo de execução com os cenários de sucesso e erro.
5. Se necessário, capture uma largura móvel pelas ferramentas do navegador. Nas evidências para entrega, use dados de teste e mantenha credenciais e tokens fora das capturas.
