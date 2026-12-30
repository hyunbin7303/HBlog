import createClient from 'openapi-fetch';
import type { components, paths } from './schema';
import { expireSession, getSession, setSession } from './session';

type Schemas = components['schemas'];
export type Site = Schemas['SiteDto'];
export type Member = Schemas['MemberDto'];
export type Role = Schemas['SiteRole'];
export type Entry = Schemas['EntryDto'];
export type EntrySummary = Schemas['EntrySummaryDto'];
export type EntryType = Schemas['EntryType'];
export type EntryStatus = Schemas['EntryStatus'];
export type Media = Schemas['MediaDto'];

export const MAX_PHOTO_BYTES = 25 * 1024 * 1024;

export class ApiError extends Error {
  constructor(message: string, readonly status: number) {
    super(message);
  }
}

export const api = createClient<paths>({ baseUrl: window.location.origin });

api.use({
  onRequest({ request }) {
    const session = getSession();
    if (session) request.headers.set('Authorization', `Bearer ${session.token}`);
    return request;
  },
  onResponse({ request, response }) {
    checkSession(request.headers.get('Authorization'), response);
  },
});

function checkSession(authorization: string | null, response: Response) {
  if (response.status === 401 && authorization) expireSession(authorization.replace('Bearer ', ''));
}

/** Turns a failed response into an error with a message a person can read. */
export async function call<T>(request: Promise<{ data?: T; error?: unknown; response: Response }>): Promise<T> {
  let result;
  try {
    result = await request;
  } catch {
    throw new ApiError('Could not reach the server. Check your connection and try again.', 0);
  }
  if (!result.response.ok) throw new ApiError(errorMessage(result.error, result.response.status), result.response.status);
  return result.data as T;
}

export function errorMessage(error: unknown, status: number): string {
  if (status === 401) return 'Please sign in again.';
  if (status === 403) return 'Only an owner of this site can do that.';
  if (status === 413) return 'That file is too large.';
  if (status >= 500 && status !== 503) return 'Something went wrong on the server. Please try again.';
  if (typeof error === 'string' && error) return error;
  if (Array.isArray(error)) return error.map((e: { description?: string }) => e.description).filter(Boolean).join(' ');
  if (error && typeof error === 'object') {
    const { detail, errors, title } = error as { detail?: string; errors?: Record<string, string[]>; title?: string };
    if (errors) return Object.values(errors).flat().join(' ');
    if (detail || title) return (detail ?? title)!;
  }
  return `The request failed (${status}).`;
}

export async function signIn(userName: string, password: string) {
  try {
    const account = await call(api.POST('/api/account/login', { body: { userName: userName.trim(), password } }));
    saveAccount(account);
  } catch (e) {
    if (e instanceof ApiError && e.status === 401) throw new ApiError('Those sign-in details do not match an account.', 401);
    throw e;
  }
}

function saveAccount(account: Schemas['AccountDto']) {
  setSession({ username: account.username!, token: account.token!, refreshToken: account.refreshToken!, savedAt: Date.now(), isAdmin: account.isAdmin });
}

/**
 * Renews the week-long sign-in once a day. Failing is harmless: the current token keeps
 * working until it runs out, and then the password is asked for.
 */
export async function renewSession() {
  const session = getSession();
  if (!session || session.expired || Date.now() - session.savedAt < 24 * 60 * 60 * 1000) return;
  const { token, refreshToken } = session;
  const { data } = await api.POST('/api/account/refresh', { body: { token, refreshToken } }).catch(() => ({ data: undefined }));
  if (data && getSession()?.token === token) saveAccount(data);
}

export async function uploadPhoto(siteId: string, file: File): Promise<Media> {
  if (file.size > MAX_PHOTO_BYTES) throw new ApiError('Photos can be up to 25 MB.', 413);
  const body = new FormData();
  body.set('File', file);
  const authorization = `Bearer ${getSession()?.token}`;
  return call(
    fetch(`/api/sites/${siteId}/media`, { method: 'POST', body, headers: { Authorization: authorization } }).then(async (response) => {
      checkSession(authorization, response);
      const json = await response.json().catch(() => undefined);
      return response.ok ? { data: json as Media, response } : { error: json, response };
    }),
  );
}
