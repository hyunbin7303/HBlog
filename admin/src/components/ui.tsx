import { useEffect, useRef, type ReactNode } from 'react';

export function Dialog({ title, onClose, wide, children }: { title: string; onClose?: () => void; wide?: boolean; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const dialog = ref.current!;
    dialog.showModal();
    return () => dialog.close();
  }, []);
  return (
    <dialog
      ref={ref}
      className={wide ? 'wide' : undefined}
      aria-label={title}
      onCancel={(e) => {
        // File inputs inside the dialog send a cancel event of their own.
        if (e.target !== e.currentTarget) return;
        e.preventDefault();
        onClose?.();
      }}
      // React would otherwise pass these on to the form the dialog was opened from.
      onSubmit={(e) => e.stopPropagation()}
      onKeyDown={(e) => {
        if (!onClose && e.key === 'Escape') e.preventDefault();
      }}
    >
      <div className="dialog-head">
        <h2>{title}</h2>
        {onClose && <button type="button" className="quiet" onClick={onClose}>Close</button>}
      </div>
      {children}
    </dialog>
  );
}

export const Problem = ({ error, retry }: { error: Error | null; retry?: () => void }) =>
  error && (
    <div className="problem" role="alert">
      <span>{error.message}</span>
      {retry && <button type="button" onClick={retry}>Try again</button>}
    </div>
  );

export const Loading = () => <p className="muted" role="status">Loading…</p>;

export function Field({ label, hint, children }: { label: string; hint?: ReactNode; children: ReactNode }) {
  return (
    <label className="field">
      <span>{label}</span>
      {children}
      {hint && <small>{hint}</small>}
    </label>
  );
}

export const formatDate = (iso: string) => new Date(iso).toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
