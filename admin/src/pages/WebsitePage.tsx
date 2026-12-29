import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type ReactNode } from 'react';
import { Link } from 'react-router';
import { api, call, errorMessage } from '../api/client';
import { Connection, connectionQuery, CopyButton } from '../components/Connection';
import { Field, formatDate, Loading, Problem } from '../components/ui';
import { buildPrompt, isLocalAddress } from '../prompt';
import { useSite } from './SiteLayout';

type Key = { id: string; name: string; value: string; lastUsedAt: string | null };

export function WebsitePage() {
  const site = useSite();
  const isOwner = site.role === 'Owner';
  const connection = useQuery(connectionQuery(site.id));
  const [keyId, setKeyId] = useState<string | null>(null);
  const keys = connection.data?.keys ?? [];
  const key = keys.find((k) => k.id === keyId) ?? keys[0];

  return (
    <>
      <div className="page-head"><h1>Website</h1></div>
      <p className="muted">Your website is separate from this tool. An AI tool can build it for you, and it will show whatever you publish here.</p>
      {connection.isPending && <Loading />}
      {connection.data && !key && <FirstKey isOwner={isOwner} />}
      {key && (
        <>
          {keys.length > 1 && (
            <Field label="Key to use">
              <select value={key.id} onChange={(e) => setKeyId(e.target.value)}>
                {keys.map((k) => <option key={k.id} value={k.id}>{k.name}</option>)}
              </select>
            </Field>
          )}
          <Prompt apiKey={key.value} />
          <Check key={key.id} apiKey={key} allowed={connection.data!.allowedOrigins} />
        </>
      )}
      <Connection isOwner={isOwner} />
    </>
  );
}

function FirstKey({ isOwner }: { isOwner: boolean }) {
  const site = useSite();
  const queryClient = useQueryClient();
  const create = useMutation({
    mutationFn: () => call(api.POST('/api/sites/{siteId}/keys', { params: { path: { siteId: site.id } }, body: { name: 'My website' } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: connectionQuery(site.id).queryKey }),
  });
  if (!isOwner) return <p className="empty">Ask an owner of this site to create a key first.</p>;
  return (
    <section className="panel">
      <h2>Build your website</h2>
      <p>Get instructions you can paste into an AI tool. They already contain everything it needs to show your posts and galleries.</p>
      <Problem error={create.error} />
      <div className="actions"><button className="primary" disabled={create.isPending} onClick={() => create.mutate()}>Get started</button></div>
    </section>
  );
}

function Prompt({ apiKey }: { apiKey: string }) {
  const site = useSite();
  const storageKey = `hblog.wishes.${site.id}`;
  const [wishes, setWishes] = useState(() => localStorage.getItem(storageKey) ?? '');
  const prompt = buildPrompt({ siteName: site.name, origin: window.location.origin, apiKey, wishes });
  return (
    <section className="panel">
      <h2>Build your website</h2>
      {isLocalAddress(window.location.hostname) && (
        <p className="notice">
          This address works only on this computer or network. AI tools that run online, and websites you put online, cannot reach it
          until this tool is online too. An AI tool on this computer works fine.
        </p>
      )}
      <ol className="steps">
        <li>Describe the website you would like.</li>
        <li>Copy the instructions and paste them into an AI tool that can build websites.</li>
        <li>Ask it for changes until you like the result, then follow its steps to put the website online.</li>
      </ol>
      <Field label="What should it be like?" hint="Colours, mood, a website you like, what it is about. Any language works.">
        <textarea rows={4} maxLength={4000} value={wishes} placeholder="A calm travel diary with big photos and warm colours."
          onChange={(e) => { setWishes(e.target.value); localStorage.setItem(storageKey, e.target.value); }} />
      </Field>
      <div className="actions"><CopyButton text={prompt} primary>Copy instructions</CopyButton></div>
      <details>
        <summary>Show the instructions</summary>
        <textarea className="prompt" aria-label="Instructions" rows={18} readOnly value={prompt} onFocus={(e) => e.target.select()} />
      </details>
    </section>
  );
}

type Line = { good: boolean; text: ReactNode };

/** Asks the public API the same questions a website would. */
async function readAsWebsite(key: string) {
  const get = async (path: string) => {
    let response;
    try {
      response = await fetch(`/v1${path}`, { headers: { 'X-Api-Key': key }, cache: 'no-store' });
    } catch {
      throw new Error('Could not reach the server. Check your connection and try again.');
    }
    const body = await response.json().catch(() => null);
    // A refused key is a finding here, not a sign-in that ran out.
    if (!response.ok) throw new Error(response.status === 401 ? body?.detail : errorMessage(body, response.status));
    return body;
  };
  const [posts, galleries] = await Promise.all([get('/posts?pageSize=1'), get('/galleries?pageSize=1')]);
  return { posts: posts.total as number, galleries: galleries.total as number };
}

const count = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

function Check({ apiKey, allowed }: { apiKey: Key; allowed: string[] }) {
  const site = useSite();
  const queryClient = useQueryClient();
  const check = useMutation({
    mutationFn: async () => {
      const [content] = await Promise.all([
        readAsWebsite(apiKey.value),
        queryClient.invalidateQueries({ queryKey: connectionQuery(site.id).queryKey }),
      ]);
      return content;
    },
  });

  const lines: Line[] = [];
  if (check.data) {
    const { posts, galleries } = check.data;
    lines.push({ good: true, text: 'The key works.' });
    lines.push(posts + galleries > 0
      ? { good: true, text: `Websites can see ${count(posts, 'post', 'posts')} and ${count(galleries, 'gallery', 'galleries')}.` }
      : { good: false, text: <>Nothing is published yet, so your website will be empty. <Link to="../posts">Publish a post</Link> first.</> });
    lines.push(allowed.length === 0
      ? { good: true, text: 'Any website may use your keys.' }
      : { good: true, text: `Only these websites may use your keys: ${allowed.join(', ')}. If yours is missing, add it below.` });
    lines.push(apiKey.lastUsedAt
      ? { good: true, text: `A website last used this key on ${formatDate(apiKey.lastUsedAt)}.` }
      : { good: false, text: 'No website has used this key yet. Open your website once, then check again.' });
  }

  return (
    <section>
      <h2>Is it working?</h2>
      <p className="muted">If your website shows nothing, this tells you whether the problem is here or in the website.</p>
      <div className="actions"><button disabled={check.isPending} onClick={() => check.mutate()}>{check.isPending ? 'Checking…' : 'Check the connection'}</button></div>
      <Problem error={check.error} />
      <ul className="checks" aria-live="polite">
        {lines.map((line, i) => (
          <li key={i}><span className={line.good ? 'good' : 'todo'} aria-label={line.good ? 'Good' : 'To do'}>{line.good ? '✓' : '!'}</span><span>{line.text}</span></li>
        ))}
      </ul>
      {check.data && lines.every((l) => l.good) && (
        <p>Everything is fine on this side. If the website still looks wrong, tell your AI tool what you see, along with any message in the browser’s console.</p>
      )}
    </section>
  );
}
