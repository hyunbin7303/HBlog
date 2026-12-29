import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { api, call } from '../api/client';
import { useSession } from '../api/session';
import { CopyButton } from '../components/Connection';
import { Field, Problem } from '../components/ui';
import { isLocalAddress } from '../prompt';

/** For the administrator, to help someone who is locked out. */
export function PasswordLinksPage() {
  const session = useSession();
  const [account, setAccount] = useState('');
  const create = useMutation({
    mutationFn: () => call(api.POST('/api/admin/password-resets', { body: { account: account.trim() } })),
    onSuccess: () => setAccount(''),
  });
  // After the #, the token is never sent to a server while the page loads.
  const link = create.data && `${window.location.origin}/admin/reset#${create.data.token}`;
  if (!session?.isAdmin) return <main className="narrow"><Problem error={new Error('Only the administrator can open this page.')} /></main>;

  return (
    <main className="narrow">
      <h1>Reset a password</h1>
      <p className="muted">
        Creates a link that lets someone choose a new password. Whoever has the link gets into the account, so first make sure
        the request really comes from that person, for example by calling them.
      </p>
      <form className="inline-form" onSubmit={(e) => { e.preventDefault(); create.mutate(); }}>
        <Field label="Username or email"><input value={account} onChange={(e) => setAccount(e.target.value)} required maxLength={256} autoCapitalize="none" /></Field>
        <button className="primary" disabled={create.isPending}>Create link</button>
      </form>
      <Problem error={create.error} />
      {link && (
        <div className="panel stack" role="status">
          <p>Send this link to <strong>{create.data!.userName}</strong>{create.data!.email && ` (${create.data!.email})`}. It is shown only now, and works once within 24 hours.</p>
          <div className="link-box">
            <input readOnly aria-label="Reset link" value={link} onFocus={(e) => e.target.select()} />
            <CopyButton key={link} text={link} primary>Copy link</CopyButton>
          </div>
          {isLocalAddress(window.location.hostname) && <p className="notice">This link works only on this computer or network until this tool is online.</p>}
        </div>
      )}
    </main>
  );
}
