import { useQuery } from '@tanstack/react-query';
import { NavLink, Outlet, useOutletContext, useParams } from 'react-router';
import { api, call, type Site } from '../api/client';
import { Loading, Problem } from '../components/ui';

export const useSite = () => useOutletContext<Site>();

export function SiteLayout() {
  const siteId = useParams().siteId!;
  const site = useQuery({
    queryKey: ['site', siteId],
    queryFn: () => call(api.GET('/api/sites/{siteId}', { params: { path: { siteId } } })),
  });
  // Keep showing the page if only a later refresh failed.
  if (!site.data) return <main>{site.error ? <Problem error={site.error} retry={() => void site.refetch()} /> : <Loading />}</main>;
  return (
    <div className="site">
      <nav aria-label={site.data.name}>
        <strong>{site.data.name}</strong>
        <NavLink to="posts">Posts</NavLink>
        <NavLink to="galleries">Galleries</NavLink>
        <NavLink to="photos">Photos</NavLink>
        <NavLink to="website">Website</NavLink>
        <NavLink to="settings">Settings</NavLink>
      </nav>
      <main key={siteId}><Outlet context={site.data} /></main>
    </div>
  );
}
