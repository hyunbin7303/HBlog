import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useLocation, useNavigate } from 'react-router';
import { api, call } from '../api/client';
import { setSession, useSession } from '../api/session';
import { Loading, Problem } from '../components/ui';
import { SignIn } from './SignIn';

/** Where invite links lead, for new people and for those who already have an account. */
export function InvitePage() {
  const token = useLocation().hash.slice(1);
  const session = useSession();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const signedIn = session && !session.expired;

  const offer = useQuery({
    queryKey: ['invite', token],
    queryFn: () => call(api.POST('/api/invites/check', { body: { token } })),
    enabled: token !== '',
    staleTime: Infinity,
  });
  const accept = useMutation({
    mutationFn: () => call(api.POST('/api/invites/accept', { body: { token } })),
    onSuccess: async ({ siteId }) => {
      await queryClient.invalidateQueries({ queryKey: ['sites'] });
      await navigate(`/sites/${siteId}`, { replace: true });
    },
  });

  if (!token || offer.error)
    return (
      <main className="sign-in">
        <h1>Invite</h1>
        <Problem error={offer.error ?? new Error('This link is not complete. Copy all of it and try again.')} />
        <Link to="/">Go to sign in</Link>
      </main>
    );
  if (!offer.data) return <main className="sign-in"><Loading /></main>;

  const { siteName, role } = offer.data;
  const welcome = siteName
    ? `You are invited to ${role === 'Owner' ? 'run' : 'write on'} ${siteName}.`
    : 'You are invited to create a site of your own.';

  if (!signedIn)
    return (
      <main className="sign-in">
        <p className="notice">{welcome}</p>
        {/* A new account has already joined. Someone who signs in still has to accept, below. */}
        <SignIn invite={token} onDone={(created) => { if (created) void navigate('/', { replace: true }); }} />
      </main>
    );
  return (
    <main className="sign-in">
      <h1>{siteName ? `Join ${siteName}` : 'Invite'}</h1>
      <p>{siteName ? welcome : 'This invite creates a new account, and you already have one. You can start another site any time.'}</p>
      <p className="muted">You are signed in as {session.username}.</p>
      <Problem error={accept.error} />
      <div className="actions">
        {siteName
          ? <button className="primary" disabled={accept.isPending} onClick={() => accept.mutate()}>Join</button>
          : <Link to="/" className="button primary">Go to your sites</Link>}
        <button onClick={() => { setSession(null); queryClient.removeQueries({ predicate: (q) => q.queryKey[0] !== 'invite' }); }}>Use another account</button>
      </div>
    </main>
  );
}
