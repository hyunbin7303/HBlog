import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { api, call } from '../api/client';
import { Field, Loading, Problem } from '../components/ui';

export const sitesQuery = { queryKey: ['sites'], queryFn: () => call(api.GET('/api/sites')) };

export function SitesPage() {
  const sites = useQuery(sitesQuery);
  const [creating, setCreating] = useState(false);

  if (sites.isPending) return <main><Loading /></main>;
  if (sites.error) return <main><Problem error={sites.error} retry={() => void sites.refetch()} /></main>;

  const showForm = creating || sites.data.length === 0;
  return (
    <main className="narrow">
      <div className="page-head">
        <h1>{sites.data.length === 0 ? 'Create your first site' : 'Your sites'}</h1>
        {!showForm && <button onClick={() => setCreating(true)}>New site</button>}
      </div>
      {sites.data.length === 0 && (
        <p className="muted">Joining someone else’s site? Ask them to add your email address in their site’s settings.</p>
      )}
      {showForm && <NewSite onCancel={sites.data.length > 0 ? () => setCreating(false) : undefined} />}
      <ul className="rows">
        {sites.data.map((site) => (
          <li key={site.id}>
            <Link to={`/sites/${site.id}`} className="row-link">
              <strong>{site.name}</strong>
              <span className="muted">{site.role}</span>
            </Link>
          </li>
        ))}
      </ul>
    </main>
  );
}

const slugify = (name: string) =>
  name.normalize('NFKD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 60);

function NewSite({ onCancel }: { onCancel?: () => void }) {
  const [name, setName] = useState('');
  const [slug, setSlug] = useState<string | null>(null);
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const create = useMutation({
    mutationFn: () => call(api.POST('/api/sites', { body: { name: name.trim(), slug: slug ?? slugify(name) } })),
    onSuccess: (site) => {
      void queryClient.invalidateQueries({ queryKey: ['sites'] });
      void navigate(`/sites/${site.id}`);
    },
  });
  return (
    <form className="stack panel" onSubmit={(e) => { e.preventDefault(); create.mutate(); }}>
      <Field label="Name"><input value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} autoFocus /></Field>
      <Field label="Short name" hint="Identifies the site to your frontend. Small letters, numbers and hyphens.">
        <input value={slug ?? slugify(name)} onChange={(e) => setSlug(e.target.value)} required pattern="[a-z0-9]+(-[a-z0-9]+)*" autoCapitalize="none" />
      </Field>
      <Problem error={create.error} />
      <div className="actions">
        <button className="primary" disabled={create.isPending}>Create site</button>
        {onCancel && <button type="button" onClick={onCancel}>Cancel</button>}
      </div>
    </form>
  );
}
