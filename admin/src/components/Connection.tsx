import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, call } from '../api/client';
import { useSite } from '../pages/SiteLayout';
import { Field, formatDate, Loading, Problem } from './ui';

export const connectionQuery = (siteId: string) => ({
  queryKey: ['connection', siteId],
  queryFn: () => call(api.GET('/api/sites/{siteId}/connection', { params: { path: { siteId } } })),
});

/** The keys and websites that may read this site's content. */
export function Connection({ isOwner }: { isOwner: boolean }) {
  const site = useSite();
  const path = { siteId: site.id };
  const queryClient = useQueryClient();
  const query = connectionQuery(site.id);
  const refresh = () => queryClient.invalidateQueries({ queryKey: query.queryKey });
  const connection = useQuery(query);
  const [name, setName] = useState('');
  const create = useMutation({
    mutationFn: () => call(api.POST('/api/sites/{siteId}/keys', { params: { path }, body: { name: name.trim() } })),
    onSuccess: () => { setName(''); return refresh(); },
  });
  const remove = useMutation({
    mutationFn: (keyId: string) => call(api.DELETE('/api/sites/{siteId}/keys/{keyId}', { params: { path: { ...path, keyId } } })),
    onSuccess: refresh,
  });

  return (
    <section>
      <h2>Keys</h2>
      <p className="muted">
        A key lets a website read this site’s published posts and galleries. Keys can only read, so it is fine that
        visitors can find them in your website’s code.
      </p>
      {connection.isPending && <Loading />}
      <Problem error={connection.error ?? remove.error} />
      <ul className="rows">
        {connection.data?.keys.map((key) => (
          <li key={key.id} className="key">
            <span className="row-text">
              <strong>{key.name}</strong>
              <code>{key.value}</code>
              <span className="muted">{key.lastUsedAt ? `Last used ${formatDate(key.lastUsedAt)}` : 'Not used yet'}</span>
            </span>
            <CopyButton text={key.value} label={`Copy key ${key.name}`} />
            {isOwner && (
              <button className="danger" aria-label={`Delete key ${key.name}`} disabled={remove.isPending}
                onClick={() => { if (window.confirm(`Delete the key “${key.name}”? Any website that uses it stops showing your content.`)) remove.mutate(key.id); }}>
                Delete
              </button>
            )}
          </li>
        ))}
      </ul>
      {isOwner && connection.data && (
        <>
          <form className="inline-form" onSubmit={(e) => { e.preventDefault(); create.mutate(); }}>
            <Field label="New key for"><input value={name} onChange={(e) => setName(e.target.value)} placeholder="My website" required maxLength={50} /></Field>
            <button disabled={create.isPending}>Create key</button>
          </form>
          <Problem error={create.error} />
          <AllowedWebsites key={connection.data.allowedOrigins.join()} saved={connection.data.allowedOrigins} onSaved={refresh} />
        </>
      )}
    </section>
  );
}

/** Shows for a moment whether copying worked. */
export function CopyButton({ text, label, children = 'Copy', primary }: { text: string; label?: string; children?: string; primary?: boolean }) {
  const [state, setState] = useState<string | null>(null);
  return (
    <button type="button" aria-label={label} className={primary ? 'primary' : undefined} onClick={() => {
      // Browsers allow copying only on https and localhost.
      const copied = navigator.clipboard ? navigator.clipboard.writeText(text) : Promise.reject(new Error());
      copied.then(() => setState('Copied'), () => setState('Select it to copy'));
      setTimeout(() => setState(null), 2500);
    }}>
      <span aria-live="polite">{state ?? children}</span>
    </button>
  );
}

function AllowedWebsites({ saved, onSaved }: { saved: string[]; onSaved: () => Promise<void> }) {
  const site = useSite();
  const [text, setText] = useState(saved.join('\n'));
  const save = useMutation({
    mutationFn: () => call(api.PUT('/api/sites/{siteId}/allowed-origins', {
      params: { path: { siteId: site.id } },
      body: { origins: text.split(/[\s,]+/).filter(Boolean) },
    })),
    onSuccess: (result) => { setText(result.origins.join('\n')); return onSaved(); },
  });
  return (
    <form className="stack" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <Field label="Websites that may use the keys"
        hint="One address per line. Leave empty to allow any website, which is easiest while you are building. Your own computer always works.">
        <textarea rows={3} value={text} placeholder="https://example.com" autoCapitalize="none" spellCheck={false} onChange={(e) => setText(e.target.value)} />
      </Field>
      <Problem error={save.error} />
      <div className="actions"><button disabled={save.isPending || text.trim() === saved.join('\n')}>Save websites</button></div>
    </form>
  );
}
