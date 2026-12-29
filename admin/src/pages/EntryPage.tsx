import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useBeforeUnload, useBlocker, useLocation, useNavigate, useParams } from 'react-router';
import { api, call, type Entry, type EntryType } from '../api/client';
import { ItemList, newKey, type Item } from '../components/ItemList';
import { RichText } from '../components/RichText';
import { TagInput } from '../components/TagInput';
import { Field, formatDate, Loading, Problem } from '../components/ui';
import { useSite } from './SiteLayout';

export function EntryPage({ type }: { type: EntryType }) {
  const site = useSite();
  const { entryId } = useParams();
  const location = useLocation();
  // An entry created on this page keeps its editor, so saving does not disturb the cursor.
  const [created, setCreated] = useState<{ entry: Entry; key: string } | null>(null);
  const isNew = entryId === 'new';
  const justCreated = created?.entry.id === entryId ? created : null;

  const query = useQuery({
    queryKey: ['entry', site.id, entryId],
    queryFn: () => call(api.GET('/api/sites/{siteId}/entries/{entryId}', { params: { path: { siteId: site.id, entryId: entryId! } } })),
    enabled: !isNew && !justCreated,
    // Never start editing from an old copy.
    gcTime: 0,
    staleTime: Infinity,
  });

  if (isNew) return <EntryEditor key={location.key} type={type} entry={null} onCreated={(entry) => setCreated({ entry, key: location.key })} />;
  if (justCreated) return <EntryEditor key={justCreated.key} type={type} entry={justCreated.entry} />;
  if (query.data) return <EntryEditor key={entryId} type={type} entry={query.data} />;
  return query.error ? <Problem error={query.error} retry={() => void query.refetch()} /> : <Loading />;
}

type Form = { title: string; body: string; items: Item[]; tags: string[]; excerpt: string; slug: string };

const toForm = (entry: Entry | null): Form => ({
  title: entry?.title ?? '',
  body: entry?.body ?? '',
  items: entry?.items.map((i) => ({ key: newKey(), photo: i.photo ?? undefined, videoUrl: i.video?.url, caption: i.caption ?? '' })) ?? [],
  tags: entry?.tags.map((t) => t.name) ?? [],
  excerpt: entry?.excerpt ?? '',
  slug: entry?.slug ?? '',
});

const toBody = (form: Form) => ({
  title: form.title.trim(),
  body: form.body,
  excerpt: form.excerpt,
  slug: form.slug.trim() || null,
  tags: form.tags,
  items: form.items.map((i) => ({ mediaId: i.photo?.id ?? null, videoUrl: i.videoUrl ?? null, caption: i.caption || null })),
});
const fingerprint = (form: Form) => JSON.stringify(toBody(form));

function EntryEditor({ type, entry: loaded, onCreated }: { type: EntryType; entry: Entry | null; onCreated?: (entry: Entry) => void }) {
  const site = useSite();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [entry, setEntry] = useState(loaded);
  const [form, setForm] = useState(() => toForm(loaded));
  const [saved, setSaved] = useState(() => fingerprint(toForm(loaded)));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<Error | null>(null);
  const [message, setMessage] = useState('');
  const leaving = useRef(false);

  const dirty = fingerprint(form) !== saved;
  const published = entry?.status === 'Published';
  const noun = type === 'Post' ? 'post' : 'gallery';
  const set = useCallback((change: Partial<Form>) => { setMessage(''); setForm((f) => ({ ...f, ...change })); }, []);

  const blocker = useBlocker(({ currentLocation, nextLocation }) =>
    dirty && !leaving.current && currentLocation.pathname !== nextLocation.pathname);
  useEffect(() => {
    if (blocker.state !== 'blocked') return;
    if (window.confirm('You have changes that are not saved. Leave without saving?')) blocker.proceed();
    else blocker.reset();
  }, [blocker]);
  useBeforeUnload((e) => { if (dirty) e.preventDefault(); });

  const listPath = `../${type === 'Post' ? 'posts' : 'galleries'}`;
  const path = (id: string) => ({ params: { path: { siteId: site.id, entryId: id } } });

  async function save(): Promise<Entry> {
    if (entry && !dirty) return entry;
    const sent = form;
    if (!sent.title.trim()) throw new Error('Give it a title first.');
    const body = toBody(sent);
    const result = entry
      ? await call(api.PUT('/api/sites/{siteId}/entries/{entryId}', { ...path(entry.id), body }))
      : await call(api.POST('/api/sites/{siteId}/entries', { params: { path: { siteId: site.id } }, body: { ...body, type } }));
    // The server may tidy the address. Anything typed meanwhile stays and still counts as unsaved.
    setEntry(result);
    setSaved(fingerprint({ ...sent, slug: result.slug }));
    setForm((f) => (f.slug === sent.slug ? { ...f, slug: result.slug } : f));
    return result;
  }

  async function run(action: () => Promise<string | null>) {
    if (busy) return;
    setBusy(true);
    setError(null);
    setMessage('');
    try {
      const done = await action();
      if (done) setMessage(done);
      for (const key of ['entries', 'tags', 'media']) void queryClient.invalidateQueries({ queryKey: [key, site.id] });
    } catch (e) {
      setError(e as Error);
    } finally {
      setBusy(false);
    }
  }

  /** Moves from ".../new" to the entry's own address, last so that the blocker sees a saved form. */
  async function settle(result: Entry) {
    if (!onCreated) return;
    onCreated(result);
    leaving.current = true;
    await navigate(`${listPath}/${result.id}`, { replace: true });
    leaving.current = false;
  }

  const saveNow = () => run(async () => {
    const result = await save();
    await settle(result);
    return published ? 'Updated' : 'Draft saved';
  });
  const setPublished = (publish: boolean) => run(async () => {
    const result = await save();
    try {
      setEntry(publish
        ? await call(api.POST('/api/sites/{siteId}/entries/{entryId}/publish', path(result.id)))
        : await call(api.POST('/api/sites/{siteId}/entries/{entryId}/unpublish', path(result.id))));
    } finally {
      await settle(result);
    }
    return publish ? 'Published' : 'Back to draft';
  });
  const remove = () => {
    if (!window.confirm(`Delete “${entry!.title}” permanently? This cannot be undone.`)) return;
    void run(async () => {
      await call(api.DELETE('/api/sites/{siteId}/entries/{entryId}', path(entry!.id)));
      leaving.current = true;
      await navigate(listPath);
      return null;
    });
  };

  const saveRef = useRef(saveNow);
  saveRef.current = saveNow;
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 's') { e.preventDefault(); void saveRef.current(); }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  const items = (
    <section>
      <h2>Photos and videos</h2>
      <p className="muted">{type === 'Post' ? 'Shown with the post, in this order.' : 'Shown in this order.'} The first photo is the cover.</p>
      <ItemList siteId={site.id} items={form.items} onChange={(change) => { setMessage(''); setForm((f) => ({ ...f, items: change(f.items) })); }} />
    </section>
  );
  const text = <RichText siteId={site.id} initial={form.body} onChange={(body) => set({ body })} />;

  return (
    <div className="entry">
      <div className="entry-bar">
        <span className={published ? 'badge live' : 'badge'}>{published ? 'Published' : 'Draft'}</span>
        <span role="status">{busy ? 'Saving…' : dirty ? 'Not saved yet' : message}</span>
        <span className="spacer" />
        <button type="button" disabled={busy || (!dirty && !!entry)} className={published ? 'primary' : undefined} onClick={() => void saveNow()}>
          {published ? 'Update' : 'Save draft'}
        </button>
        {published
          ? <button type="button" disabled={busy} onClick={() => void setPublished(false)}>Unpublish</button>
          : <button type="button" disabled={busy} className="primary" onClick={() => void setPublished(true)}>Publish</button>}
      </div>
      <Problem error={error} />
      <input className="title" aria-label="Title" placeholder={type === 'Post' ? 'Post title' : 'Gallery title'} maxLength={200}
        value={form.title} onChange={(e) => set({ title: e.target.value })} autoFocus={!loaded} />
      {type === 'Post' ? <>{text}{items}</> : <>{items}{text}</>}
      <section className="stack panel">
        <h2>Details</h2>
        <TagInput siteId={site.id} tags={form.tags} onChange={(tags) => set({ tags })} />
        <Field label="Summary" hint="A sentence or two for lists and link previews.">
          <textarea rows={2} maxLength={500} value={form.excerpt} onChange={(e) => set({ excerpt: e.target.value })} />
        </Field>
        <Field label="Web address" hint={published ? 'Changing this breaks links people already shared.' : 'Made from the title if left empty.'}>
          <input value={form.slug} maxLength={200} onChange={(e) => set({ slug: e.target.value })} />
        </Field>
        {entry && (
          <div className="actions">
            <small>
              {entry.authorName && `By ${entry.authorName}. `}Created {formatDate(entry.createdAt)}.
              {entry.publishedAt && ` First published ${formatDate(entry.publishedAt)}.`}
            </small>
            <span className="spacer" />
            <button type="button" className="danger" disabled={busy} onClick={remove}>Delete {noun}</button>
          </div>
        )}
      </section>
    </div>
  );
}
