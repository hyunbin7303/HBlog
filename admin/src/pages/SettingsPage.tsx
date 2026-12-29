import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { api, call, type Member, type Role } from '../api/client';
import { useSession } from '../api/session';
import { Connection } from '../components/Connection';
import { Field, Loading, Problem } from '../components/ui';
import { useSite } from './SiteLayout';

export function SettingsPage() {
  const site = useSite();
  const isOwner = site.role === 'Owner';
  return (
    <>
      <div className="page-head"><h1>Settings</h1></div>
      {isOwner ? <SiteForm /> : <p className="muted">Only an owner can change these settings.</p>}
      <Connection isOwner={isOwner} />
      <Members isOwner={isOwner} />
    </>
  );
}

function SiteForm() {
  const site = useSite();
  const [name, setName] = useState(site.name);
  const [slug, setSlug] = useState(site.slug);
  const queryClient = useQueryClient();
  const save = useMutation({
    mutationFn: () => call(api.PUT('/api/sites/{siteId}', { params: { path: { siteId: site.id } }, body: { name: name.trim(), slug } })),
    onSuccess: () => Promise.all([
      queryClient.invalidateQueries({ queryKey: ['site', site.id] }),
      queryClient.invalidateQueries({ queryKey: ['sites'] }),
    ]),
  });
  return (
    <form className="stack panel" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <Field label="Site name"><input value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} /></Field>
      <Field label="Short name" hint="Identifies the site to your frontend. Small letters, numbers and hyphens.">
        <input value={slug} onChange={(e) => setSlug(e.target.value)} required pattern="[a-z0-9]+(-[a-z0-9]+)*" autoCapitalize="none" />
      </Field>
      <Problem error={save.error} />
      <div className="actions">
        <button className="primary" disabled={save.isPending || (name.trim() === site.name && slug === site.slug)}>Save settings</button>
        {save.isSuccess && <span role="status">Settings saved</span>}
      </div>
    </form>
  );
}

function Members({ isOwner }: { isOwner: boolean }) {
  const site = useSite();
  const me = useSession()?.username;
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [email, setEmail] = useState('');
  const [role, setRole] = useState<Role>('Editor');
  const path = { siteId: site.id };
  const members = useQuery({
    queryKey: ['members', site.id],
    queryFn: () => call(api.GET('/api/sites/{siteId}/members', { params: { path } })),
  });
  const refresh = () => Promise.all([
    queryClient.invalidateQueries({ queryKey: ['members', site.id] }),
    queryClient.invalidateQueries({ queryKey: ['site', site.id] }),
  ]);
  const add = useMutation({
    mutationFn: () => call(api.POST('/api/sites/{siteId}/members', { params: { path }, body: { email: email.trim(), role } })),
    onSuccess: () => { setEmail(''); return refresh(); },
  });
  const change = useMutation({
    mutationFn: (m: { userId: string; role: Role }) =>
      call(api.PUT('/api/sites/{siteId}/members/{userId}', { params: { path: { ...path, userId: m.userId } }, body: { role: m.role } })),
    onSuccess: refresh,
  });
  const remove = useMutation({
    mutationFn: (m: Member) => call(api.DELETE('/api/sites/{siteId}/members/{userId}', { params: { path: { ...path, userId: m.userId } } })),
    onSuccess: async (_, m) => {
      if (m.userName !== me) return refresh();
      await queryClient.invalidateQueries({ queryKey: ['sites'] });
      await navigate('/');
    },
  });

  return (
    <section>
      <h2>People</h2>
      <p className="muted">Editors work on posts, galleries and photos. Owners can also change settings and people.</p>
      {members.isPending && <Loading />}
      <Problem error={members.error ?? change.error ?? remove.error} />
      <ul className="rows">
        {members.data?.map((m) => (
          <li key={m.userId} className="member">
            <span className="row-text"><strong>{m.userName}</strong><span className="muted">{m.email}</span></span>
            {isOwner ? (
              <>
                <select aria-label={`Role of ${m.userName}`} value={m.role} disabled={change.isPending}
                  onChange={(e) => {
                    const next = e.target.value as Role;
                    if (m.userName === me && !window.confirm('Stop being an owner? Another owner would have to undo this.')) return;
                    change.mutate({ userId: m.userId, role: next });
                  }}>
                  <option>Editor</option>
                  <option>Owner</option>
                </select>
                <button className="danger" disabled={remove.isPending}
                  onClick={() => { if (window.confirm(`Remove ${m.userName === me ? 'yourself' : m.userName} from ${site.name}?`)) remove.mutate(m); }}>
                  Remove
                </button>
              </>
            ) : <span className="muted">{m.role}</span>}
          </li>
        ))}
      </ul>
      {isOwner && (
        <form className="add-member" onSubmit={(e) => { e.preventDefault(); add.mutate(); }}>
          <Field label="Add someone by email" hint="They need to create an account first.">
            <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </Field>
          <select aria-label="Role" value={role} onChange={(e) => setRole(e.target.value as Role)}>
            <option>Editor</option>
            <option>Owner</option>
          </select>
          <button disabled={add.isPending}>Add</button>
          <Problem error={add.error} />
        </form>
      )}
    </section>
  );
}
