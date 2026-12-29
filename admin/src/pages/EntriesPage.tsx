import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useDeferredValue, useState } from 'react';
import { Link } from 'react-router';
import { api, call, type EntryStatus, type EntryType } from '../api/client';
import { formatDate, Loading, Problem } from '../components/ui';
import { useSite } from './SiteLayout';

const PAGE_SIZE = 20;

export function EntriesPage({ type }: { type: EntryType }) {
  const site = useSite();
  const [status, setStatus] = useState<EntryStatus | ''>('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const query = { Type: type, Status: status || undefined, Search: useDeferredValue(search.trim()) || undefined, Page: page, PageSize: PAGE_SIZE };
  const entries = useQuery({
    queryKey: ['entries', site.id, query],
    queryFn: () => call(api.GET('/api/sites/{siteId}/entries', { params: { path: { siteId: site.id }, query } })),
    placeholderData: keepPreviousData,
  });
  const noun = type === 'Post' ? 'post' : 'gallery';
  const pages = Math.ceil((entries.data?.total ?? 0) / PAGE_SIZE);

  return (
    <>
      <div className="page-head">
        <h1>{type === 'Post' ? 'Posts' : 'Galleries'}</h1>
        <Link to="new" className="button primary">New {noun}</Link>
      </div>
      <div className="filters">
        <input type="search" placeholder="Search titles" aria-label="Search titles" maxLength={100} value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        <select aria-label="Status" value={status} onChange={(e) => { setStatus(e.target.value as EntryStatus | ''); setPage(1); }}>
          <option value="">All</option>
          <option value="Draft">Drafts</option>
          <option value="Published">Published</option>
        </select>
      </div>
      <Problem error={entries.error} retry={() => void entries.refetch()} />
      {entries.isPending && <Loading />}
      {entries.data?.items.length === 0 && (
        <p className="empty">{search || status ? `No ${type === 'Post' ? 'posts' : 'galleries'} match.` : `Nothing here yet. Start with a new ${noun}; it stays a draft until you publish it.`}</p>
      )}
      <ul className="rows">
        {entries.data?.items.map((entry) => (
          <li key={entry.id}>
            <Link to={entry.id} className="row-link">
              {entry.cover ? <img src={entry.cover.sizes[0]?.url ?? entry.cover.url} alt="" loading="lazy" /> : <span className="no-cover" />}
              <span className="row-text">
                <strong>{entry.title}</strong>
                <span className="muted">
                  {entry.status === 'Published' && entry.publishedAt ? `Published ${formatDate(entry.publishedAt)}` : `Edited ${formatDate(entry.updatedAt)}`}
                  {entry.tags.length > 0 && ` · ${entry.tags.map((t) => t.name).join(', ')}`}
                </span>
              </span>
              {entry.status === 'Draft' && <span className="badge">Draft</span>}
            </Link>
          </li>
        ))}
      </ul>
      {pages > 1 && (
        <div className="pager">
          <button disabled={page <= 1} onClick={() => setPage(page - 1)}>Newer</button>
          <span>Page {page} of {pages}</span>
          <button disabled={page >= pages} onClick={() => setPage(page + 1)}>Older</button>
        </div>
      )}
    </>
  );
}
