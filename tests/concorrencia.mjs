import assert from "node:assert/strict";
import { randomInt } from "node:crypto";

const baseUrl = process.env.BANCOTECH_URL || "http://localhost:5168";
let token;

async function chamar(caminho, method = "GET", dados, jwt = token) {
  const headers = { Accept: "application/json" };
  if (jwt) headers.Authorization = `Bearer ${jwt}`;
  if (dados) headers["Content-Type"] = "application/json";

  const resposta = await fetch(baseUrl + caminho, {
    method,
    headers,
    body: dados ? JSON.stringify(dados) : undefined
  });
  return { status: resposta.status, corpo: resposta.status === 204 ? null : await resposta.json() };
}

const idTeste = Date.now();
const credenciais = { email: `concorrencia.${idTeste}@example.test`, senha: "SenhaDeTeste2026!" };
const cpf = String(randomInt(0, 100_000_000_000)).padStart(11, "0");
const cadastro = await chamar("/api/auth/cadastro", "POST", {
  ...credenciais, cpf, nome: "Teste Concorrência", confirmacaoSenha: credenciais.senha
});
assert.equal(cadastro.status, 201);
const login = await chamar("/api/auth/login", "POST", credenciais);
assert.equal(login.status, 200);
token = login.corpo.token;

async function abrir(tipo) {
  const conta = await chamar("/api/contas", "POST", { tipo });
  assert.equal(conta.status, 201);
  return `/api/contas/${conta.corpo.id}`;
}

function depositar(conta, centavos) {
  return chamar(`${conta}/depositos`, "POST", { valorCentavos: String(centavos) });
}

const corrente = await abrir("Corrente");
const depositos = await Promise.all(Array.from({ length: 12 }, () => depositar(corrente, 100)));
assert.ok(depositos.every(({ status }) => status === 200));
assert.equal((await chamar(corrente)).corpo.saldoCentavos, "1200");

const saques = await Promise.all(Array.from({ length: 6 }, () =>
  chamar(`${corrente}/saques`, "POST", { valorCentavos: "400" })));
assert.equal(saques.filter(({ status }) => status === 200).length, 2);
assert.equal(saques.filter(({ status }) => status === 409).length, 4);
assert.equal((await chamar(corrente)).corpo.saldoCentavos, "0");

const extrato = await chamar(`${corrente}/extrato`);
assert.equal(extrato.corpo.length, 14);
assert.ok(extrato.corpo.filter(({ tipo }) => tipo === "Saque").every(({ taxaCentavos }) => taxaCentavos === "200"));
console.log("12 depósitos e 6 saques concorrentes mantiveram o saldo e as 14 movimentações válidas.");

assert.equal((await chamar(corrente, "PUT", { tipo: "Poupanca" })).status, 405);
assert.equal((await chamar(corrente, "DELETE")).status, 204);
assert.equal((await chamar(`${corrente}/extrato`)).status, 409);
assert.equal((await depositar(corrente, 100)).status, 409);

const outroCliente = { email: `outro.${idTeste}@example.test`, senha: credenciais.senha };
const outroCadastro = await chamar("/api/auth/cadastro", "POST", {
  ...outroCliente,
  cpf: String(randomInt(0, 100_000_000_000)).padStart(11, "0"),
  nome: "Outro Cliente",
  confirmacaoSenha: outroCliente.senha
});
assert.equal(outroCadastro.status, 201);
const outroLogin = await chamar("/api/auth/login", "POST", outroCliente);
assert.equal(outroLogin.status, 200);
assert.equal((await chamar(`${corrente}/reativacao`, "PUT", undefined, outroLogin.corpo.token)).status, 403);
assert.equal((await chamar(`${corrente}/reativacao`, "PUT", undefined, null)).status, 401);

const reativacoes = await Promise.all([
  chamar(`${corrente}/reativacao`, "PUT"),
  chamar(`${corrente}/reativacao`, "PUT")
]);
for (const reativacao of reativacoes) {
  assert.equal(reativacao.status, 200);
  assert.equal(reativacao.corpo.status, "Ativa");
  assert.equal(reativacao.corpo.tipo, "Corrente");
  assert.equal(reativacao.corpo.saldoCentavos, "0");
}
assert.deepEqual((await chamar(`${corrente}/extrato`)).corpo, extrato.corpo);
console.log("A reativação concorrente preservou tipo, saldo e histórico após o bloqueio do extrato.");

const poupanca = await abrir("Poupanca");
const [encerramento, deposito] = await Promise.all([
  chamar(poupanca, "DELETE"), depositar(poupanca, 100)
]);
const encerrada = encerramento.status === 204;
assert.equal(encerramento.status, encerrada ? 204 : 409);
assert.equal(deposito.status, encerrada ? 409 : 200);
assert.equal((await chamar(poupanca)).corpo.saldoCentavos, encerrada ? "0" : "100");
const extratoPoupanca = await chamar(`${poupanca}/extrato`);
assert.equal(extratoPoupanca.status, encerrada ? 409 : 200);
if (!encerrada) assert.equal(extratoPoupanca.corpo.length, 1);
console.log("Encerramento e depósito concorrentes produziram um único resultado consistente.");

const contaLimite = await abrir("Poupanca");
const maximo = "9223372036854775807";
const maiorDeposito = await chamar(`${contaLimite}/depositos`, "POST", { valor: "92.233.720.368.547.758,07" });
assert.equal(maiorDeposito.status, 200);
assert.equal(maiorDeposito.corpo.conta.saldoCentavos, maximo);
assert.equal((await depositar(contaLimite, 1)).status, 400);
assert.equal((await chamar(`${contaLimite}/extrato`)).corpo.length, 1);
console.log("O limite de long manteve a precisão e o depósito excedente foi rejeitado.");

const contaReais = await abrir("Poupanca");
for (const [valor, esperado] of [["5.000", "500000"], ["0,50", "50"], ["1.234,5", "123450"], ["25000", "2500000"]]) {
  const depositoReais = await chamar(`${contaReais}/depositos`, "POST", { valor });
  assert.equal(depositoReais.status, 200);
  assert.equal(depositoReais.corpo.transacao.valorCentavos, esperado);
}

const saqueReais = await chamar(`${contaReais}/saques`, "POST", { valor: "5.000,50" });
assert.equal(saqueReais.status, 200);
assert.equal(saqueReais.corpo.transacao.valorCentavos, "500050");
assert.equal(saqueReais.corpo.conta.saldoCentavos, "2623450");

for (const valor of ["5.00", "5,000", "50.00,00", "0,00", "-5", "92.233.720.368.547.758,08"]) {
  const depositoInvalido = await chamar(`${contaReais}/depositos`, "POST", { valor });
  assert.equal(depositoInvalido.status, 400, valor);
}
assert.equal((await chamar(`${contaReais}/depositos`, "POST", { valor: "500", valorCentavos: "500" })).status, 400);
assert.equal((await chamar(contaReais)).corpo.saldoCentavos, "2623450");
assert.equal((await chamar(`${contaReais}/extrato`)).corpo.length, 5);
console.log("Valores em reais validaram pontos de milhar, centavos, limites e formatos inválidos.");
