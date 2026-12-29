import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router';
import { api, call, signIn } from '../api/client';
import { Field, Loading, Problem } from '../components/ui';

/** Where password links lead. */
export function ResetPage() {
  const token = useLocation().hash.slice(1);
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [password, setPassword] = useState('');
  const [again, setAgain] = useState('');
  const account = useQuery({
    queryKey: ['reset', token],
    queryFn: () => call(api.POST('/api/password-resets/check', { body: { token } })),
    enabled: token !== '',
    staleTime: Infinity,
  });
  const save = useMutation({
    mutationFn: async () => {
      if (password !== again) throw new Error('The two passwords are not the same.');
      await call(api.POST('/api/password-resets/use', { body: { token, password } }));
    },
    onSuccess: async () => {
      // The password is changed by now. If signing in fails, the sign-in page takes over.
      await signIn(account.data!.userName, password).catch(() => undefined);
      await navigate('/', { replace: true });
      // Someone else may have been signed in on this browser.
      queryClient.clear();
      await queryClient.invalidateQueries();
    },
  });

  if (!token || account.error)
    return (
      <main className="sign-in">
        <h1>New password</h1>
        <Problem error={account.error ?? new Error('This link is not complete. Copy all of it and try again.')} />
        <Link to="/">Go to sign in</Link>
      </main>
    );
  if (!account.data) return <main className="sign-in"><Loading /></main>;
  return (
    <main className="sign-in">
      <h1>Choose a new password</h1>
      <p>For the account <strong>{account.data.userName}</strong>. You will be signed out on your other devices.</p>
      <form className="stack" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
        <input type="text" name="username" autoComplete="username" value={account.data.userName} readOnly hidden />
        <Field label="New password" hint="6 to 20 characters, with a capital letter, a small letter and a number.">
          <input type="password" autoComplete="new-password" minLength={6} maxLength={20} required autoFocus value={password} onChange={(e) => setPassword(e.target.value)} />
        </Field>
        <Field label="Type it again">
          <input type="password" autoComplete="new-password" required value={again} onChange={(e) => setAgain(e.target.value)} />
        </Field>
        <Problem error={save.error} />
        <button className="primary" disabled={save.isPending}>Save password</button>
      </form>
    </main>
  );
}
