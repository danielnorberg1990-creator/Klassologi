// Klient mot Klassologi-API:t. Alla svar är camelCase (ASP.NET-default) och
// tidsstämpelar är UTC med "Z"-markör (UtcDateTimeJsonConverter).

export type Role = "student" | "student_rep" | "teacher" | "admin";

export interface Profile {
  id: number;
  email: string;
  displayName: string;
  createdAt: string;
}

export interface ClassListItem {
  id: number;
  name: string;
  role: Role;
  createdAt: string;
}

export interface Member {
  userId: number;
  displayName: string;
  email: string;
  role: Role;
  joinedAt: string;
  isCurrentUser: boolean;
}

export interface Invite {
  id: number;
  email: string;
  role: Role;
  createdAt: string;
}

export interface ClassDetail {
  id: number;
  name: string;
  createdAt: string;
  members: Member[];
  invites: Invite[];
}

export interface ReactionCount {
  reaction: string;
  count: number;
}

export interface PostSummary {
  id: number;
  title: string;
  authorId: number;
  authorName: string;
  createdAt: string;
  commentCount: number;
  reactions: ReactionCount[];
  canEdit: boolean;
}

export interface Comment {
  id: number;
  authorId: number;
  authorName: string;
  body: string;
  createdAt: string;
  updatedAt: string;
  canEdit: boolean;
}

export interface Post extends PostSummary {
  body: string;
  updatedAt: string;
  myReactions: string[];
  comments: Comment[];
  canDelete: boolean;
}

export class ApiError extends Error {
  readonly status: number;
  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(path, {
    credentials: "same-origin",
    ...init,
    headers: init?.body ? { "Content-Type": "application/json" } : undefined,
  });
  if (res.status === 204) return undefined as T;
  const data: unknown = await res.json().catch(() => ({}));
  if (!res.ok) {
    const message =
      typeof data === "object" && data !== null && "error" in data && typeof data.error === "string"
        ? data.error
        : `Oväntat svar (${res.status})`;
    throw new ApiError(res.status, message);
  }
  return data as T;
}

export const api = {
  me: () => request<Profile>("/api/me"),
  updateProfile: (displayName: string) =>
    request<void>("/api/me", { method: "PATCH", body: JSON.stringify({ displayName }) }),
  login: (email: string, displayName: string) =>
    request<{ userId: number; email: string; displayName: string }>("/api/dev/login", {
      method: "POST",
      body: JSON.stringify({ email, displayName }),
    }),
  logout: () => request<void>("/api/dev/logout", { method: "POST" }),

  classes: () => request<ClassListItem[]>("/api/classes"),
  createClass: (name: string) =>
    request<{ id: number }>("/api/classes", { method: "POST", body: JSON.stringify({ name }) }),
  classDetail: (id: number) => request<ClassDetail>(`/api/classes/${id}`),
  renameClass: (id: number, name: string) =>
    request<void>(`/api/classes/${id}`, { method: "PATCH", body: JSON.stringify({ name }) }),
  deleteClass: (id: number) => request<void>(`/api/classes/${id}`, { method: "DELETE" }),

  addMember: (classId: number, email: string, role: Role) =>
    request<void>(`/api/classes/${classId}/members`, { method: "POST", body: JSON.stringify({ email, role }) }),
  setMemberRole: (classId: number, userId: number, role: Role) =>
    request<void>(`/api/classes/${classId}/members/${userId}`, { method: "PATCH", body: JSON.stringify({ role }) }),
  removeMember: (classId: number, userId: number) =>
    request<void>(`/api/classes/${classId}/members/${userId}`, { method: "DELETE" }),

  invite: (classId: number, email: string, role: Role) =>
    request<void>(`/api/classes/${classId}/invites`, { method: "POST", body: JSON.stringify({ email, role }) }),
  revokeInvite: (classId: number, inviteId: number) =>
    request<void>(`/api/classes/${classId}/invites/${inviteId}`, { method: "DELETE" }),

  posts: (classId: number) => request<PostSummary[]>(`/api/classes/${classId}/posts`),
  post: (classId: number, postId: number) => request<Post>(`/api/classes/${classId}/posts/${postId}`),
  createPost: (classId: number, title: string, body: string) =>
    request<{ id: number }>(`/api/classes/${classId}/posts`, { method: "POST", body: JSON.stringify({ title, body }) }),
  updatePost: (classId: number, postId: number, title: string, body: string) =>
    request<void>(`/api/classes/${classId}/posts/${postId}`, { method: "PATCH", body: JSON.stringify({ title, body }) }),
  deletePost: (classId: number, postId: number) =>
    request<void>(`/api/classes/${classId}/posts/${postId}`, { method: "DELETE" }),

  addComment: (classId: number, postId: number, body: string) =>
    request<{ id: number }>(`/api/classes/${classId}/posts/${postId}/comments`, { method: "POST", body: JSON.stringify({ body }) }),
  updateComment: (classId: number, postId: number, commentId: number, body: string) =>
    request<void>(`/api/classes/${classId}/posts/${postId}/comments/${commentId}`, { method: "PATCH", body: JSON.stringify({ body }) }),
  deleteComment: (classId: number, postId: number, commentId: number) =>
    request<void>(`/api/classes/${classId}/posts/${postId}/comments/${commentId}`, { method: "DELETE" }),

  setReaction: (classId: number, postId: number, reaction: string) =>
    request<{ reaction: string; removed: boolean }>(`/api/classes/${classId}/posts/${postId}/reactions`, {
      method: "POST",
      body: JSON.stringify({ reaction }),
    }),
  removeReaction: (classId: number, postId: number, reaction: string) =>
    request<void>(`/api/classes/${classId}/posts/${postId}/reactions/${reaction}`, { method: "DELETE" }),
};