import { useState, type FormEvent } from 'react';
import { api, call, signIn } from '../api/client';
import { Field, Problem } from '../components/ui';

/** With a username it only asks for that person's password. */
export function SignIn({ username, onDone }: { username?: string; onDone?: () => void }) {
  const [creating, setCreating] = useState(false);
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
      if (creating) {
        const body = { userName, password, email: get('email'), firstName: get('firstName'), lastName: get('lastName') };
        await call(api.POST('/api/account/register', { body }));
      }
      await signIn(userName, password);
      onDone?.();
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
        <Field label="Username">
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
    <main className="sign-in">
      <h1>{creating ? 'Create your account' : 'Sign in to HBlog'}</h1>
      {form}
      <button className="quiet" onClick={() => { setCreating(!creating); setError(null); }}>
        {creating ? 'I already have an account' : 'Create an account'}
      </button>
    </main>
  );
}
