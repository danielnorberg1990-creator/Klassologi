import { html } from "lit-html";
import { api } from "./api";
import type { ClassDetail, Member, PostSummary, Role } from "./api";
import { act, fmtDate, isStaff, navigate, REACTIONS, ROLE_LABELS } from "./shared";

type Tab = "board" | "members" | "invites";

let activeClassId: number | null = null;
let activeTab: Tab = "board";
let renaming = false;

function myRole(cls: ClassDetail): Role | undefined {
  return cls.members.find((m) => m.isCurrentUser)?.role;
}

function roleOptions(roles: Role[]) {
  return roles.map((r) => html`<option value=${r}>${ROLE_LABELS[r]}</option>`);
}

export async function renderClass(classId: number) {
  if (activeClassId !== classId) {
    activeClassId = classId;
    activeTab = "board";
    renaming = false;
  }
  const [cls, posts] = await Promise.all([api.classDetail(classId), api.posts(classId)]);
  const staff = isStaff(myRole(cls));
  const tab = activeTab === "invites" && !staff ? "board" : activeTab;

  return html`
    <div class="page-head">
      <div>
        ${renaming
          ? renameForm(cls)
          : html`
              <h1>${cls.name}</h1>
              <p class="muted">Skapad ${fmtDate(cls.createdAt)}</p>
            `}
      </div>
      ${staff
        ? html`
            <div class="stack-inline">
              ${renaming
                ? null
                : html`<button class="ghost" @click=${() => { renaming = true; void renderClass(cls.id); }}>Byt namn</button>`}
              <button class="ghost danger" @click=${() => onDeleteClass(cls)}>Ta bort klass</button>
            </div>
          `
        : null}
    </div>

    <nav class="tabs">
      <button class=${tab === "board" ? "tab active" : "tab"} @click=${() => setTab("board")}>
        Anslagstavlan
      </button>
      <button class=${tab === "members" ? "tab active" : "tab"} @click=${() => setTab("members")}>
        Medlemmar (${cls.members.length})
      </button>
      ${staff
        ? html`
            <button class=${tab === "invites" ? "tab active" : "tab"} @click=${() => setTab("invites")}>
              Inbjudningar (${cls.invites.length})
            </button>
          `
        : null}
    </nav>

    ${tab === "board" ? boardTab(cls, posts, staff) : null}
    ${tab === "members" ? membersTab(cls, staff) : null}
    ${tab === "invites" && staff ? invitesTab(cls) : null}
  `;
}

function setTab(tab: Tab) {
  activeTab = tab;
  void renderClass(activeClassId!);
}

function renameForm(cls: ClassDetail) {
  return html`
    <form class="rename-form" @submit=${(e: Event) => onRename(e, cls)}>
      <input name="name" .value=${cls.name} required maxlength="100" />
      <button type="submit">Spara</button>
      <button type="button" class="ghost" @click=${() => { renaming = false; void renderClass(cls.id); }}>
        Avbryt
      </button>
    </form>
  `;
}

// --- Anslagstavlan (UC-08 – UC-11) ---

function boardTab(cls: ClassDetail, posts: PostSummary[], staff: boolean) {
  return html`
    ${staff
      ? html`
          <form class="card stack" @submit=${(e: Event) => onCreatePost(e, cls.id)}>
            <h2>Nytt inlägg</h2>
            <label>
              Rubrik
              <input name="title" required maxlength="200" />
            </label>
            <label>
              Innehåll
              <textarea name="body" required rows="5"></textarea>
            </label>
            <button type="submit">Publicera</button>
          </form>
        `
      : null}
    ${posts.length === 0
      ? html`<p class="muted">Inga inlägg ännu.</p>`
      : html`
          <div class="post-list">
            ${posts.map((p) => postCard(p, cls.id))}
          </div>
        `}
  `;
}

function postCard(p: PostSummary, classId: number) {
  const summary = p.reactions
    .filter((r) => r.count > 0)
    .map((r) => {
      const def = REACTIONS.find((x) => x.value === r.reaction);
      return def ? `${def.emoji} ${r.count}` : "";
    })
    .filter(Boolean)
    .join(" ");
  return html`
    <a class="card post-card" href="#/class/${classId}/post/${p.id}">
      <div class="post-card-head">
        <span class="post-title">${p.title}</span>
        <span class="muted">${fmtDate(p.createdAt)}</span>
      </div>
      <div class="muted">
        ${p.authorName} · ${p.commentCount} kommentar${p.commentCount === 1 ? "" : "er"}
        ${summary !== "" ? html` · ${summary}` : null}
      </div>
    </a>
  `;
}

async function onCreatePost(e: Event, classId: number) {
  e.preventDefault();
  const data = new FormData(e.currentTarget as HTMLFormElement);
  await act(async () => {
    const created = await api.createPost(classId, String(data.get("title")), String(data.get("body")));
    navigate(`/class/${classId}/post/${created.id}`);
  });
}

// --- Medlemmar (UC-02 – UC-04) ---

function membersTab(cls: ClassDetail, staff: boolean) {
  const allRoles = ["student", "student_rep", "teacher", "admin"] as Role[];
  return html`
    <div class="card">
      <h2>Medlemmar</h2>
      <table class="table">
        <thead>
          <tr>
            <th>Namn</th>
            <th>E-post</th>
            <th>Roll</th>
            <th>Medlem sedan</th>
            ${staff ? html`<th></th>` : null}
          </tr>
        </thead>
        <tbody>
          ${cls.members.map((m) => html`
            <tr>
              <td>${m.displayName}${m.isCurrentUser ? html` <span class="muted">(du)</span>` : null}</td>
              <td>${m.email}</td>
              <td>
                ${staff
                  ? html`
                      <select
                        .value=${m.role}
                        @change=${(e: Event) => onRoleChange(e.currentTarget as HTMLSelectElement, cls.id, m)}
                      >
                        ${roleOptions(allRoles)}
                      </select>
                    `
                  : html`<span class="badge">${ROLE_LABELS[m.role]}</span>`}
              </td>
              <td>${fmtDate(m.joinedAt)}</td>
              ${staff
                ? html`
                    <td>
                      <button class="ghost danger small" @click=${() => onRemoveMember(cls.id, m)}>
                        Ta bort
                      </button>
                    </td>
                  `
                : null}
            </tr>
          `)}
        </tbody>
      </table>
    </div>
    ${staff
      ? html`
          <form class="card stack" @submit=${(e: Event) => onAddMember(e, cls.id)}>
            <h3>Lägg till medlem</h3>
            <label>
              E-postadress (befintlig användare)
              <input type="email" name="email" required />
            </label>
            <label>
              Roll
              <select name="role">${roleOptions(allRoles)}</select>
            </label>
            <button type="submit">Lägg till</button>
          </form>
        `
      : null}
  `;
}

async function onRoleChange(select: HTMLSelectElement, classId: number, member: Member) {
  await act(() => api.setMemberRole(classId, member.userId, select.value as Role));
}

async function onAddMember(e: Event, classId: number) {
  e.preventDefault();
  const data = new FormData(e.currentTarget as HTMLFormElement);
  await act(() => api.addMember(classId, String(data.get("email")), String(data.get("role")) as Role));
}

async function onRemoveMember(classId: number, member: Member) {
  if (!confirm(`Ta bort ${member.displayName} ur klassen?`)) return;
  await act(() => api.removeMember(classId, member.userId));
}

// --- Inbjudningar (UC-02) ---

function invitesTab(cls: ClassDetail) {
  const inviteRoles = ["student", "teacher", "admin"] as Role[];
  return html`
    <form class="card stack" @submit=${(e: Event) => onInvite(e, cls.id)}>
      <h2>Inbjudningar</h2>
      <label>
        E-postadress
        <input type="email" name="email" required />
      </label>
      <label>
        Roll
        <select name="role">${roleOptions(inviteRoles)}</select>
      </label>
      <button type="submit">Skicka inbjudan</button>
    </form>
    ${cls.invites.length === 0
      ? html`<p class="muted">Inga inbjudningar skickats.</p>`
      : html`
          <div class="card invite-list">
            ${cls.invites.map(
              (i) => html`
                <div class="invite-row">
                  <span>${i.email}</span>
                  <span class="badge">${ROLE_LABELS[i.role]}</span>
                  <span class="muted">${fmtDate(i.createdAt)}</span>
                  <button class="ghost danger small" @click=${() => onRevoke(cls.id, i.id)}>Ångra</button>
                </div>
              `,
            )}
          </div>
        `}
  `;
}

async function onInvite(e: Event, classId: number) {
  e.preventDefault();
  const data = new FormData(e.currentTarget as HTMLFormElement);
  await act(() => api.invite(classId, String(data.get("email")), String(data.get("role")) as Role));
}

async function onRevoke(classId: number, inviteId: number) {
  await act(() => api.revokeInvite(classId, inviteId));
}

// --- Klassens grunddata (UC-01, UC-04, UC-05) ---

async function onRename(e: Event, cls: ClassDetail) {
  e.preventDefault();
  const name = String(new FormData(e.currentTarget as HTMLFormElement).get("name"));
  await act(async () => {
    await api.renameClass(cls.id, name);
    renaming = false;
  });
}

async function onDeleteClass(cls: ClassDetail) {
  if (!confirm(`Ta bort klassen ${cls.name} och allt dess innehåll?`)) return;
  await act(async () => {
    await api.deleteClass(cls.id);
    activeClassId = null;
    navigate("/");
  });
}