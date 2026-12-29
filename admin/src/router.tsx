import { lazy, Suspense } from 'react';
import { createBrowserRouter, Navigate } from 'react-router';
import { App } from './App';
import { EntriesPage } from './pages/EntriesPage';
import { InvitePage } from './pages/InvitePage';
import { PasswordLinksPage } from './pages/PasswordLinksPage';
import { PhotosPage } from './pages/PhotosPage';
import { ResetPage } from './pages/ResetPage';
import { SettingsPage } from './pages/SettingsPage';
import { SiteLayout } from './pages/SiteLayout';
import { SitesPage } from './pages/SitesPage';
import { WebsitePage } from './pages/WebsitePage';
import { Loading, Problem } from './components/ui';

// The editor is most of the app's size, so lists and photos do not wait for it.
const EntryPage = lazy(() => import('./pages/EntryPage').then((m) => ({ default: m.EntryPage })));
const editor = (type: 'Post' | 'Gallery') => <Suspense fallback={<Loading />}><EntryPage key={type} type={type} /></Suspense>;

export const router = createBrowserRouter(
  [
    { path: '/invite', element: <InvitePage /> },
    { path: '/reset', element: <ResetPage /> },
    {
      path: '/',
      element: <App />,
      children: [
        { index: true, element: <SitesPage /> },
        { path: 'password-links', element: <PasswordLinksPage /> },
        {
          path: 'sites/:siteId',
          element: <SiteLayout />,
          children: [
            { index: true, element: <Navigate to="posts" replace /> },
            { path: 'posts', element: <EntriesPage key="Post" type="Post" /> },
            { path: 'posts/:entryId', element: editor('Post') },
            { path: 'galleries', element: <EntriesPage key="Gallery" type="Gallery" /> },
            { path: 'galleries/:entryId', element: editor('Gallery') },
            { path: 'photos', element: <PhotosPage /> },
            { path: 'website', element: <WebsitePage /> },
            { path: 'settings', element: <SettingsPage /> },
          ],
        },
        { path: '*', element: <Problem error={new Error('This page does not exist.')} /> },
      ],
    },
  ],
  { basename: '/admin' },
);
