import assert from "node:assert/strict";
import { randomInt } from "node:crypto";

const baseUrl = process.env.BANCOTECH_URL || "http://localhost:5168";
let token;

async function chamar(caminho, method = "GET", dados) {
  const headers = { Accept: "application/json" };
  if (token) headers.Authorization = `Bearer ${token}`;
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

const poupanca = await abrir("Poupanca");
const [encerramento, deposito] = await Promise.all([
  chamar(poupanca, "DELETE"), depositar(poupanca, 100)
]);
const encerrada = encerramento.status === 204;
assert.equal(encerramento.status, encerrada ? 204 : 409);
assert.equal(deposito.status, encerrada ? 409 : 200);
assert.equal((await chamar(poupanca)).corpo.saldoCentavos, encerrada ? "0" : "100");
assert.equal((await chamar(`${poupanca}/extrato`)).corpo.length, encerrada ? 0 : 1);
console.log("Encerramento e depósito concorrentes produziram um único resultado consistente.");

const contaLimite = await abrir("Poupanca");
const maximo = "9223372036854775807";
const maiorDeposito = await depositar(contaLimite, maximo);
assert.equal(maiorDeposito.status, 200);
assert.equal(maiorDeposito.corpo.conta.saldoCentavos, maximo);
assert.equal((await depositar(contaLimite, 1)).status, 400);
assert.equal((await chamar(`${contaLimite}/extrato`)).corpo.length, 1);
console.log("O limite de long manteve a precisão e o depósito excedente foi rejeitado.");
