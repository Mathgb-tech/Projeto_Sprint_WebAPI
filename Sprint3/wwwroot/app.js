"use strict";

const el = (id) => document.getElementById(id);
const tipos = { Corrente: "Corrente", Poupanca: "Poupança", Empresarial: "Empresarial" };
const inteiros = new Intl.NumberFormat("pt-BR");
const datas = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeStyle: "short" });
const chaveSessao = "bancotech.token";

let token = sessionStorage.getItem(chaveSessao);
let cliente = null;
let contas = [];
let selecionada = null;
let ocupado = false;

async function api(url, method = "GET", body) {
  const headers = { Accept: "application/json, application/problem+json" };
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers["Content-Type"] = "application/json";

  let response;
  try {
    response = await fetch(url, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  } catch {
    throw new Error("Não foi possível conectar ao BancoTech. Tente novamente.");
  }

  if (!response.ok) {
    if (response.status === 401 && token) {
      sair();
      throw new Error("Sua sessão expirou. Entre novamente.");
    }

    const problem = await response.json().catch(() => ({}));
    const erros = Object.values(problem.errors || {}).flat();
    const mensagem = response.status >= 500
      ? "Ocorreu um erro no servidor. Tente novamente."
      : problem.detail || erros.join(" ") || problem.title || "Não foi possível concluir a operação.";
    throw new Error(mensagem);
  }

  return response.status === 204 ? undefined : response.json();
}

function aviso(mensagem = "", erro = false) {
  const notice = el("notice");
  notice.className = mensagem ? `notice alert alert-${erro ? "danger" : "success"}` : "notice";
  notice.textContent = mensagem;
}

async function executar(acao, dialogo) {
  if (ocupado) return;

  ocupado = true;
  const botoes = [...document.querySelectorAll("button:not(:disabled)")];
  botoes.forEach((botao) => { botao.disabled = true; });
  aviso();
  const erroDialogo = dialogo?.querySelector(".dialog-error");
  if (erroDialogo) erroDialogo.textContent = "";

  try {
    await acao();
  } catch (erro) {
    if (dialogo?.open) erroDialogo.textContent = erro.message;
    else aviso(erro.message, true);
  } finally {
    botoes.forEach((botao) => { botao.disabled = false; });
    ocupado = false;
  }
}

function formulario(id, acao, dialogo) {
  el(id).addEventListener("submit", (event) => {
    event.preventDefault();
    executar(() => acao(Object.fromEntries(new FormData(event.currentTarget)), event.submitter), dialogo);
  });
}

function alternarAutenticacao(cadastro) {
  el("login").hidden = cadastro;
  el("register").hidden = !cadastro;
  el("auth-title").textContent = cadastro ? "Crie seu cadastro" : "Acesse sua conta";
}

function sair() {
  token = null;
  cliente = null;
  contas = [];
  selecionada = null;
  sessionStorage.removeItem(chaveSessao);
  el("dashboard").hidden = true;
  el("session-actions").hidden = true;
  el("account-content").hidden = true;
  el("accounts").replaceChildren();
  el("statement").replaceChildren();
  el("greeting").textContent = "";
  el("balance").textContent = "";
  el("selected-account").textContent = "";
  document.querySelectorAll("dialog").forEach((dialogo) => {
    if (dialogo.open) dialogo.close();
  });
  ["login", "register", "profile", "movement"].forEach((id) => el(id).reset());
  el("auth").hidden = false;
  alternarAutenticacao(false);
}

function dinheiro(centavos) {
  const valor = BigInt(centavos);
  const parteInteira = inteiros.format(valor / 100n);
  const fracao = String(valor % 100n).padStart(2, "0");
  return `R$ ${parteInteira},${fracao}`;
}

function converterValor(valor) {
  const partes = /^(\d+)(?:[,.](\d{1,2}))?$/.exec(valor.trim());
  if (!partes) throw new Error("Digite um valor válido, por exemplo 25,50.");

  const centavos = BigInt(partes[1]) * 100n + BigInt((partes[2] || "").padEnd(2, "0"));
  if (centavos <= 0n || centavos > 9223372036854775807n)
    throw new Error("Digite um valor positivo dentro do limite permitido.");

  return String(centavos);
}

function celula(linha, texto, classe = "") {
  const td = linha.insertCell();
  td.textContent = texto;
  td.className = classe;
  return td;
}

function renderizarContas() {
  const tabela = el("accounts");
  tabela.replaceChildren();

  for (const conta of contas) {
    const linha = tabela.insertRow();
    const botao = document.createElement("button");
    botao.type = "button";
    botao.className = "btn account-picker";
    botao.textContent = `Conta #${conta.id}`;
    botao.setAttribute("aria-pressed", String(selecionada?.id === conta.id));
    botao.addEventListener("click", () => executar(async () => {
      await selecionarConta(conta.id);
      tabela.querySelector('[aria-pressed="true"]')?.focus({ preventScroll: true });
    }));
    linha.insertCell().append(botao);
    celula(linha, tipos[conta.tipo]);
    const ativa = conta.status === "Ativa";
    const estado = document.createElement("div");
    estado.className = "account-state";
    const status = document.createElement("span");
    status.className = ativa ? "account-status is-active" : "account-status";
    status.textContent = ativa ? "Ativa" : "Inativa";
    estado.append(status);
    if (!ativa) {
      const reativar = document.createElement("button");
      reativar.type = "button";
      reativar.className = "btn btn-link reactivate-account";
      reativar.textContent = "Reativar";
      reativar.setAttribute("aria-label", `Reativar conta #${conta.id}`);
      reativar.addEventListener("click", () => executar(async () => {
        const reativada = await api(`/api/contas/${conta.id}/reativacao`, "PUT");
        await mostrarConta(reativada);
        tabela.querySelector('[aria-pressed="true"]')?.focus({ preventScroll: true });
        aviso("Conta reativada.");
      }));
      estado.append(reativar);
    }
    linha.insertCell().append(estado);
    celula(linha, dinheiro(conta.saldoCentavos), "text-end");
  }
}

function aplicarConta(conta) {
  selecionada = conta;
  const indice = contas.findIndex((item) => item.id === conta.id);
  if (indice === -1) contas.push(conta);
  else contas[indice] = conta;

  renderizarContas();
  el("account-content").hidden = false;
  el("no-accounts").hidden = true;
  el("selected-account").textContent = `Conta #${conta.id} · ${tipos[conta.tipo]}`;
  el("balance").textContent = dinheiro(conta.saldoCentavos);
  el("withdrawal-fee").textContent = `Taxa por saque: ${dinheiro(conta.taxaSaqueCentavos)}`;
  const ativa = conta.status === "Ativa";
  el("account-actions").hidden = !ativa;
  el("closed-account").hidden = ativa;
  el("closed-movement").hidden = ativa;
  el("movement").hidden = !ativa;
  el("statement-content").hidden = !ativa;
  el("inactive-statement").hidden = ativa;
  if (!ativa) el("statement").replaceChildren();
}

function renderizarExtrato(transacoes) {
  const tabela = el("statement");
  tabela.replaceChildren();
  if (transacoes.length === 0) {
    const mensagem = celula(tabela.insertRow(), "Nenhuma movimentação nesta conta.", "text-secondary");
    mensagem.colSpan = 4;
  }

  for (const transacao of transacoes) {
    const linha = tabela.insertRow();
    const deposito = transacao.tipo === "Deposito";
    celula(linha, datas.format(new Date(transacao.dataTransacao)));
    celula(linha, deposito ? "Depósito" : "Saque", deposito ? "movement-kind credit" : "movement-kind debit");
    celula(linha, dinheiro(transacao.valorCentavos), "text-end");
    celula(linha, dinheiro(transacao.taxaCentavos), "text-end");
  }
}

async function selecionarConta(id) {
  await mostrarConta(await api(`/api/contas/${id}`));
}

async function mostrarConta(conta) {
  el("statement").replaceChildren();
  aplicarConta(conta);
  el("movement").reset();
  if (conta.status === "Ativa")
    renderizarExtrato(await api(`/api/contas/${conta.id}/extrato`));
}

async function iniciarPainel() {
  cliente = await api("/api/clientes/me");
  contas = await api("/api/contas");
  if (contas.length) await selecionarConta(contas[0].id);
  else el("no-accounts").hidden = false;

  el("greeting").textContent = `Olá, ${cliente.nome}`;
  el("auth").hidden = true;
  el("dashboard").hidden = false;
  el("session-actions").hidden = false;
}

function abrirDialogo(dialogo) {
  dialogo.querySelector(".dialog-error").textContent = "";
  dialogo.showModal();
}

el("show-register").addEventListener("click", () => { aviso(); alternarAutenticacao(true); });
el("show-login").addEventListener("click", () => { aviso(); alternarAutenticacao(false); });
el("logout").addEventListener("click", () => { sair(); aviso("Você saiu da sua conta."); });
el("open-account").addEventListener("click", () => {
  el("account-form").reset();
  abrirDialogo(el("account-dialog"));
});
el("close-account").addEventListener("click", () => {
  el("close-question").textContent = `Encerrar a conta #${selecionada.id}? Você poderá reativá-la em Minhas contas para voltar a movimentá-la ou consultar o extrato.`;
  abrirDialogo(el("close-dialog"));
});
el("edit-profile").addEventListener("click", () => {
  const campos = el("profile").elements;
  campos.nome.value = cliente.nome;
  campos.cpf.value = cliente.cpf;
  campos.email.value = cliente.email;
  abrirDialogo(el("profile-dialog"));
});

document.querySelectorAll("dialog").forEach((dialogo) => {
  dialogo.querySelector("[data-cancel]").addEventListener("click", () => dialogo.close());
  dialogo.addEventListener("cancel", (event) => { if (ocupado) event.preventDefault(); });
});

formulario("register", async (dados) => {
  if (dados.senha !== dados.confirmacaoSenha) throw new Error("As senhas precisam ser iguais.");

  await api("/api/auth/cadastro", "POST", dados);
  el("register").reset();
  el("login-email").value = dados.email;
  alternarAutenticacao(false);
  aviso("Cadastro concluído. Entre com seu e-mail e senha.");
});

formulario("login", async (dados) => {
  const sessao = await api("/api/auth/login", "POST", dados);
  token = sessao.token;
  sessionStorage.setItem(chaveSessao, token);

  try {
    await iniciarPainel();
    el("login").reset();
  } catch (erro) {
    sair();
    throw erro;
  }
});

formulario("profile", async (dados) => {
  cliente = await api("/api/clientes/me", "PUT", dados);
  el("greeting").textContent = `Olá, ${cliente.nome}`;
  el("profile-dialog").close();
  aviso("Perfil atualizado.");
}, el("profile-dialog"));

formulario("account-form", async (dados) => {
  const conta = await api("/api/contas", "POST", dados);
  aplicarConta(conta);
  renderizarExtrato([]);
  el("movement").reset();
  el("account-dialog").close();
  aviso("Conta aberta.");
}, el("account-dialog"));

formulario("close-form", async () => {
  await api(`/api/contas/${selecionada.id}`, "DELETE");
  aplicarConta({ ...selecionada, status: "Encerrada", saldoCentavos: "0" });
  el("close-dialog").close();
  aviso("Conta encerrada.");
}, el("close-dialog"));

formulario("movement", async (dados, botao) => {
  const operacao = botao?.value || "depositos";
  const id = selecionada.id;
  const resultado = await api(`/api/contas/${id}/${operacao}`, "POST", { valorCentavos: converterValor(dados.valor) });
  aplicarConta(resultado.conta);
  el("movement").reset();

  const taxa = dinheiro(resultado.transacao.taxaCentavos);
  const mensagem = operacao === "saques" ? `Saque realizado. Taxa de ${taxa}.` : "Depósito realizado.";
  try {
    renderizarExtrato(await api(`/api/contas/${id}/extrato`));
    aviso(mensagem);
  } catch (erro) {
    if (!token) throw erro;
    aviso(`${mensagem} Selecione a conta para atualizar o extrato.`, true);
  }
});

if (token) executar(iniciarPainel);
