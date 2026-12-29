import { useSyncExternalStore } from 'react';

export type Session = { username: string; token: string; refreshToken: string; savedAt: number; isAdmin?: boolean; expired?: boolean };

const KEY = 'hblog.session';
const listeners = new Set<() => void>();
let cachedRaw: string | null = null;
let cached: Session | null = null;

/** Always reads storage, so several open tabs stay in step. */
export function getSession(): Session | null {
  const raw = localStorage.getItem(KEY);
  if (raw !== cachedRaw) {
    cachedRaw = raw;
    try {
      cached = raw ? (JSON.parse(raw) as Session) : null;
    } catch {
      cached = null;
    }
  }
  return cached;
}

export function setSession(session: Session | null) {
  if (session) localStorage.setItem(KEY, JSON.stringify(session));
  else localStorage.removeItem(KEY);
  listeners.forEach((l) => l());
}

/** Keeps the page as it is and asks for the password again, so nothing typed is lost. */
export function expireSession(token: string) {
  const session = getSession();
  if (session && session.token === token && !session.expired) setSession({ ...session, expired: true });
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  window.addEventListener('storage', listener);
  return () => {
    listeners.delete(listener);
    window.removeEventListener('storage', listener);
  };
}

export const useSession = () => useSyncExternalStore(subscribe, getSession);
