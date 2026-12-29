import { useQueryClient } from '@tanstack/react-query';
import { useEffect } from 'react';
import { Link, Outlet, useNavigate } from 'react-router';
import { api } from './api/client';
import { setSession, useSession } from './api/session';
import { Dialog } from './components/ui';
import { SignIn } from './pages/SignIn';

export function App() {
  const session = useSession();
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  // The next person to sign in must not see what the last one loaded.
  const signedOut = !session;
  useEffect(() => {
    if (signedOut) queryClient.clear();
  }, [signedOut, queryClient]);

  if (!session) return <main className="sign-in"><SignIn /></main>;

  async function signOut() {
    // Leaving first gives an editor with unsaved changes the chance to object.
    await navigate('/');
    if (window.location.pathname.replace(/\/$/, '') !== '/admin') return;
    await api.POST('/api/account/revoke').catch(() => undefined);
    setSession(null);
  }

  return (
    <>
      <header className="topbar">
        <Link to="/" className="brand">HBlog</Link>
        {session.isAdmin && <Link to="/password-links">Reset a password</Link>}
        <span className="who">{session.username}</span>
        <button className="quiet" onClick={signOut}>Sign out</button>
      </header>
      <Outlet key={session.username} />
      {session.expired && (
        <Dialog title="Please sign in again">
          <p>Your sign-in ran out. This page stays as it is, so nothing you typed is lost.</p>
          <SignIn
            username={session.username}
            onDone={() => void queryClient.invalidateQueries()}
          />
        </Dialog>
      )}
    </>
  );
}
