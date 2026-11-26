import { html } from "lit-html";
import { api } from "./api";
import type { Comment, Post } from "./api";
import { act, fmtDate, navigate, REACTIONS } from "./shared";

let ctx = { classId: 0, postId: 0 };
let editingKey = "";
let editing = false;
let editingCommentId: number | null = null;

export async function renderPost(classId: number, postId: number) {
  ctx = { classId, postId };
  if (editingKey !== `${classId}/${postId}`) {
    editingKey = `${classId}/${postId}`;
    editing = false;
    editingCommentId = null;
  }
  const post = await api.post(classId, postId);
  return html`
    <a class="back" href="#/class/${classId}">← Till anslagstavlan</a>
    <article class="card post">
      ${editing ? editForm(post) : postContent(post)}
    </article>
    <section class="card">
      <h3>Reaktioner</h3>
      <div class="reactions">
        ${REACTIONS.map((r) => reactionButton(post, r.value))}
      </div>
    </section>
    <section class="card">
      <h3>Kommentarer (${post.comments.length})</h3>
      ${post.comments.length === 0 ? html`<p class="muted">Inga kommentarer än.</p>` : null}
      <div class="comments">
        ${post.comments.map((c) => commentRow(c))}
      </div>
      <form class="stack" @submit=${(e: Event) => onAddComment(e, post)}>
        <label>
          Kommentarer
          <textarea name="body" required rows="3" maxlength="10000"></textarea>
        </label>
        <button type="submit">Kommentera</button>
      </form>
    </section>
  `;
}

function postContent(post: Post) {
  const edited = post.updatedAt > post.createdAt;
  return html`
    <h1>${post.title}</h1>
    <p class="muted">av ${post.authorName} · ${fmtDate(post.createdAt)}${edited ? " · redigerad" : ""}</p>
    <div class="post-body">${post.body}</div>
    <div class="stack-inline">
      ${post.canEdit
        ? html`<button class="ghost" @click=${() => setEditing(true)}>Redigera</button>`
        : null}
      ${post.canDelete
        ? html`<button class="ghost danger" @click=${() => onDelete(post)}>Ta bort</button>`
        : null}
    </div>
  `;
}

function editForm(post: Post) {
  return html`
    <form class="stack" @submit=${(e: Event) => onSavePost(e, post)}>
      <h2>Redigera inlägg</h2>
      <label>
        Rubrik
        <input name="title" .value=${post.title} required maxlength="200" />
      </label>
      <label>
        Innehåll
        <textarea name="body" .value=${post.body} required rows="8"></textarea>
      </label>
      <div class="stack-inline">
        <button type="submit">Spara</button>
        <button type="button" class="ghost" @click=${() => setEditing(false)}>Avbryt</button>
      </div>
    </form>
  `;
}

function setEditing(value: boolean) {
  editing = value;
  void renderPost(ctx.classId, ctx.postId);
}

async function onSavePost(e: Event, post: Post) {
  e.preventDefault();
  const data = new FormData(e.currentTarget as HTMLFormElement);
  await act(async () => {
    await api.updatePost(ctx.classId, post.id, String(data.get("title")), String(data.get("body")));
    editing = false;
  });
}

async function onDelete(post: Post) {
  if (!confirm("Ta bort inlägget och alla dess kommentarer?")) return;
  await act(async () => {
    await api.deletePost(ctx.classId, post.id);
    navigate(`/class/${ctx.classId}`);
  });
}

// --- Reactions (UC-11) ---

function reactionButton(post: Post, value: string) {
  const def = REACTIONS.find((r) => r.value === value);
  if (!def) return null;
  const count = post.reactions.find((r) => r.reaction === value)?.count ?? 0;
  const active = post.myReactions.includes(value);
  return html`
    <button
      class=${active ? "reaction active" : "reaction"}
      title=${def.label}
      @click=${() => onToggleReaction(value)}
    >
      <span class="emoji">${def.emoji}</span>
      <span>${count}</span>
    </button>
  `;
}

// POST /reactions är en toggle: samma reaktion tas bort om den redan är satt.
async function onToggleReaction(value: string) {
  await act(() => api.setReaction(ctx.classId, ctx.postId, value));
}

// --- Kommentarer (UC-10) ---

function commentRow(c: Comment) {
  const edited = c.updatedAt > c.createdAt;
  return html`
    <div class="comment">
      <div class="comment-head">
        <span class="comment-author">${c.authorName}</span>
        <span class="muted">${fmtDate(c.createdAt)}${edited ? " · redigerad" : ""}</span>
        ${c.canEdit
          ? html`
              <button
                class="ghost small"
                @click=${() => { editingCommentId = c.id; void renderPost(ctx.classId, ctx.postId); }}
              >
                Redigera
              </button>
              <button class="ghost small danger" @click=${() => onDeleteComment(c)}>Ta bort</button>
            `
          : null}
      </div>
      ${editingCommentId === c.id
        ? commentEditForm(c)
        : html`<div class="comment-body">${c.body}</div>`}
    </div>
  `;
}

function commentEditForm(c: Comment) {
  return html`
    <form class="stack" @submit=${(e: Event) => onSaveComment(e, c)}>
      <textarea name="body" .value=${c.body} required rows="3" maxlength="10000"></textarea>
      <div class="stack-inline">
        <button type="submit" class="small">Spara</button>
        <button
          type="button"
          class="ghost small"
          @click=${() => { editingCommentId = null; void renderPost(ctx.classId, ctx.postId); }}
        >
          Avbryt
        </button>
      </div>
    </form>
  `;
}

async function onAddComment(e: Event, post: Post) {
  e.preventDefault();
  const body = String(new FormData(e.currentTarget as HTMLFormElement).get("body"));
  await act(() => api.addComment(ctx.classId, post.id, body));
}

async function onSaveComment(e: Event, c: Comment) {
  e.preventDefault();
  const body = String(new FormData(e.currentTarget as HTMLFormElement).get("body"));
  await act(async () => {
    await api.updateComment(ctx.classId, ctx.postId, c.id, body);
    editingCommentId = null;
  });
}

async function onDeleteComment(c: Comment) {
  if (!confirm("Ta bort kommentaren?")) return;
  await act(() => api.deleteComment(ctx.classId, ctx.postId, c.id));
}
