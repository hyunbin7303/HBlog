import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, call, type Role } from '../api/client';
import { useSite } from '../pages/SiteLayout';
import { isLocalAddress } from '../prompt';
import { CopyButton } from './Connection';
import { Field, formatDate, Loading, Problem } from './ui';

const OWN_SITE = 'own';

export function Invites() {
  const site = useSite();
  const path = { siteId: site.id };
  const queryClient = useQueryClient();
  const queryKey = ['invites', site.id];
  const refresh = () => queryClient.invalidateQueries({ queryKey });
  const [name, setName] = useState('');
  const [access, setAccess] = useState<Role | typeof OWN_SITE>('Editor');
  const invites = useQuery({ queryKey, queryFn: () => call(api.GET('/api/sites/{siteId}/invites', { params: { path } })) });
  const create = useMutation({
    mutationFn: () => call(api.POST('/api/sites/{siteId}/invites', {
      params: { path }, body: { name: name.trim(), role: access === OWN_SITE ? null : access },
    })),
    onSuccess: () => { setName(''); return refresh(); },
  });
  const cancel = useMutation({
    mutationFn: (inviteId: string) => call(api.DELETE('/api/sites/{siteId}/invites/{inviteId}', { params: { path: { ...path, inviteId } } })),
    // The list may be out of date because the invite was just used.
    onSettled: refresh,
    onSuccess: (_, inviteId) => { if (create.data?.invite.id === inviteId) create.reset(); },
  });
  // After the #, the token is never sent to a server while the page loads.
  const link = create.data && `${window.location.origin}/admin/invite#${create.data.token}`;
  const describe = (role: Role | null | undefined) => (role ? `${role} of this site` : 'Starts their own site');

  return (
    <section>
      <h2>Invites</h2>
      <p className="muted">New people need an invite link to create an account. Each link works once, for 7 days.</p>
      <form className="invite-form" onSubmit={(e) => { e.preventDefault(); create.mutate(); }}>
        <Field label="Who is it for?"><input value={name} onChange={(e) => setName(e.target.value)} placeholder="Name" required maxLength={100} /></Field>
        <Field label="They can">
          <select value={access} onChange={(e) => setAccess(e.target.value as typeof access)}>
            <option value="Editor">Edit this site</option>
            <option value="Owner">Own this site with me</option>
            <option value={OWN_SITE}>Start their own site</option>
          </select>
        </Field>
        <button disabled={create.isPending}>Create link</button>
      </form>
      <Problem error={create.error ?? cancel.error ?? invites.error} />
      {link && (
        <div className="panel stack" role="status">
          <p>Send this link to {create.data!.invite.name}. It is shown only now.</p>
          <div className="link-box">
            <input readOnly aria-label="Invite link" value={link} onFocus={(e) => e.target.select()} />
            <CopyButton key={link} text={link} primary>Copy link</CopyButton>
          </div>
          {isLocalAddress(window.location.hostname) && <p className="notice">This link works only on this computer or network until this tool is online.</p>}
        </div>
      )}
      {invites.isPending && <Loading />}
      <ul className="rows">
        {invites.data?.map((invite) => (
          <li key={invite.id} className="member">
            <span className="row-text">
              <strong>{invite.name}</strong>
              <span className="muted">{describe(invite.role)} · Works until {formatDate(invite.expiresAt)}</span>
            </span>
            <button className="danger" aria-label={`Cancel invite for ${invite.name}`} disabled={cancel.isPending} onClick={() => cancel.mutate(invite.id)}>Cancel invite</button>
          </li>
        ))}
      </ul>
    </section>
  );
}
