import { html, render } from "lit-html";
import { api, ApiError } from "./api";
import { act, message, navigate, ROLE_LABELS, setRefresh, state } from "./shared";
import { renderClass } from "./class-view";
import { renderPost } from "./post-view";

type Route =
  | { name: "login" }
  | { name: "classes" }
  | { name: "class"; classId: number }
  | { name: "post"; classId: number; postId: number };

function parseRoute(): Route {
  const parts = location.hash.replace(/^#\/?/, "").split("/").filter(Boolean);
  if (parts[0] === "login") return { name: "login" };
  if (parts[0] === "class" && parts[1] && parts[2] === "post" && parts[3])
    return { name: "post", classId: Number(parts[1]), postId: Number(parts[3]) };
  if (parts[0] === "class" && parts[1]) return { name: "class", classId: Number(parts[1]) };
  return { name: "classes" };
}

let renderToken = 0;

async function renderApp() {
  const token = ++renderToken;
  const route = parseRoute();
  let view: unknown;
  try {
    if (!state.me) {
      view = loginView();
    } else if (route.name === "login") {
      navigate("/");
      return;
    } else if (route.name === "classes") {
      view = await classesView();
    } else if (route.name === "class") {
      view = await renderClass(route.classId);
    } else {
      view = await renderPost(route.classId, route.postId);
    }
  } catch (err) {
    view = errorView(err);
  }
  if (token !== renderToken) return; // en ny render har startat
  render(appShell(view), document.getElementById("app")!);
}

export function start() {
  setRefresh(() => void renderApp());
  window.addEventListener("hashchange", () => void renderApp());
  void renderApp();
  api
    .me()
    .then((me) => {
      state.me = me;
    })
    .catch(() => {
      state.me = null;
    })
    .finally(() => void renderApp());
}

function appShell(content: unknown) {
  const me = state.me;
  return html`
    <div class="shell">
      <header class="topbar">
        <a class="brand" href="#/">Klassologi</a>
        ${me
          ? html`
              <div class="topbar-right">
                ${state.busy ? html`<span class="muted spinner">…</span>` : null}
                <span class="muted">${me.displayName}</span>
                <button class="ghost" @click=${logout}>Logga ut</button>
              </div>
            `
          : null}
      </header>
      ${state.notice !== ""
        ? html`
            <div class="notice" role="alert">
              <span>${state.notice}</span>
              <button class="ghost small" @click=${() => { state.notice = ""; void renderApp(); }}>×</button>
            </div>
          `
        : null}
      <main class="content">${content}</main>
    </div>
  `;
}

// Inloggning (Q2 är öppen): i MVP:n skapas/hämtas kontot med e-post + visningsnamn.
function loginView() {
  return html`
    <div class="card centered">
      <h1>Logga in</h1>
      <p class="muted">
        Ange e-postadress och visningsnamn. Självaste autentiseringen (konton/SSO) är inte
        beslutad ännu (Q2) – i MVP:n identifieras du med e-postadress.
      </p>
      <form class="stack" @submit=${onLogin}>
        <label>
          E-postadress
          <input type="email" name="email" required autocomplete="email" />
        </label>
        <label>
          Visningsnamn
          <input type="text" name="displayName" required autocomplete="name" maxlength="100" />
        </label>
        <button type="submit" disabled=${state.busy}>Logga in</button>
      </form>
    </div>
  `;
}

async function onLogin(e: Event) {
  e.preventDefault();
  const data = new FormData(e.currentTarget as HTMLFormElement);
  await act(async () => {
    await api.login(String(data.get("email")), String(data.get("displayName")));
    state.me = await api.me();
    navigate("/");
  });
}

async function logout() {
  await act(async () => {
    await api.logout();
    state.me = null;
    navigate("/login");
  });
}

// UC-01: användare ser alla klasser hon är medlem i, med sin roll.
async function classesView() {
  const classes = await api.classes();
  return html`
    <div class="page-head">
      <h1>Dina klasser</h1>
    </div>
    <form class="card stack" @submit=${onCreateClass}>
      <h2>Skapa klass</h2>
      <label>
        Klassnamn
        <input name="name" required maxlength="100" placeholder="t.ex. 2A" />
      </label>
      <p class="muted">Du blir klassens administratör.</p>
      <button type="submit" disabled=${state.busy}>Skapa</button>
    </form>
    ${classes.length === 0
      ? html`<p class="muted">Du är inte medlem i någon klass än.</p>`
      : html`
          <div class="class-grid">
            ${classes.map(
              (c) => html`
                <a class="card class-card" href="#/class/${c.id}">
                  <span class="class-name">${c.name}</span>
                  <span class="badge">${ROLE_LABELS[c.role]}</span>
                </a>
              `,
            )}
          </div>
        `}
  `;
}

async function onCreateClass(e: Event) {
  e.preventDefault();
  const name = String(new FormData(e.currentTarget as HTMLFormElement).get("name"));
  await act(async () => {
    const created = await api.createClass(name);
    navigate(`/class/${created.id}`);
  });
}

function errorView(err: unknown) {
  const notFound = err instanceof ApiError && err.status === 404;
  return html`
    <div class="card centered">
      <h1>${notFound ? "Hittades inte" : "Något gick fel"}</h1>
      <p>${message(err)}</p>
      <a class="btn" href="#/">Till klasslistan</a>
    </div>
  `;
}