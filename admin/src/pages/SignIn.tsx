import { useRef, useState, type FormEvent } from 'react';
import { api, call, signIn } from '../api/client';
import { Field, Problem } from '../components/ui';

/**
 * With a username it only asks for that person's password. Creating an account needs an
 * invite; onDone then says whether one was created.
 */
export function SignIn({ username, invite, onDone }: { username?: string; invite?: string; onDone?: (created: boolean) => void }) {
  const [creating, setCreating] = useState(!!invite);
  // If only signing in fails after that, trying again must not register twice.
  const registered = useRef<string | null>(null);
  const [error, setError] = useState<Error | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    const get = (name: string) => String(form.get(name) ?? '').trim();
    const userName = username ?? get('userName');
    const password = String(form.get('password'));
    setBusy(true);
    setError(null);
    try {
      if (creating && registered.current !== userName) {
        const body = { userName, password, email: get('email'), firstName: get('firstName'), lastName: get('lastName'), inviteToken: invite };
        await call(api.POST('/api/account/register', { body }));
        registered.current = userName;
      }
      await signIn(userName, password);
      onDone?.(creating);
    } catch (err) {
      setError(err as Error);
      setBusy(false);
    }
  }

  const form = (
    <form onSubmit={submit} className="stack">
      {username ? (
        <input type="hidden" name="userName" autoComplete="username" value={username} />
      ) : (
        <Field label={creating ? 'Username' : 'Username or email'}>
          <input name="userName" autoComplete="username" autoCapitalize="none" required autoFocus />
        </Field>
      )}
      {creating && (
        <>
          <Field label="First name"><input name="firstName" autoComplete="given-name" required /></Field>
          <Field label="Last name"><input name="lastName" autoComplete="family-name" required /></Field>
          <Field label="Email"><input name="email" type="email" autoComplete="email" required /></Field>
        </>
      )}
      <Field label="Password" hint={creating && '6 to 20 characters, with a capital letter, a small letter and a number.'}>
        <input
          name="password"
          type="password"
          autoComplete={creating ? 'new-password' : 'current-password'}
          minLength={creating ? 6 : undefined}
          maxLength={creating ? 20 : undefined}
          required
        />
      </Field>
      <Problem error={error} />
      <button className="primary" disabled={busy}>{creating ? 'Create account' : 'Sign in'}</button>
    </form>
  );
  if (username) return form;

  return (
    <>
      <h1>{creating ? 'Create your account' : 'Sign in to HBlog'}</h1>
      {form}
      {invite ? (
        <button className="quiet" onClick={() => { setCreating(!creating); setError(null); }}>
          {creating ? 'I already have an account' : 'Create an account'}
        </button>
      ) : <p className="muted">New here? Ask a site owner for an invite link. Forgot your password? Ask the person who runs this server for a new one.</p>}
    </>
  );
}
