import { useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useRef, useState, type DragEvent, type ReactNode } from 'react';
import { api, call, uploadPhoto, type Media } from '../api/client';
import { Dialog, Field, Loading, Problem } from './ui';

export const PHOTO_TYPES = 'image/jpeg,image/png,image/webp,image/heic,image/heif,.heic,.heif';
export const imageFiles = (data: DataTransfer | null) =>
  Array.from(data?.files ?? []).filter((f) => f.type.startsWith('image/') || /\.hei[cf]$/i.test(f.name));

/** Uploads photos one after another, because the server also prepares them one at a time. */
export function useUploader(siteId: string) {
  const queryClient = useQueryClient();
  const queue = useRef<Promise<unknown>>(Promise.resolve());
  const [progress, setProgress] = useState({ done: 0, total: 0 });
  const [failures, setFailures] = useState<string[]>([]);

  function upload(files: File[], onPhoto?: (photo: Media) => void) {
    if (files.length === 0) return;
    setFailures([]);
    setProgress((p) => (p.done === p.total ? { done: 0, total: files.length } : { ...p, total: p.total + files.length }));
    for (const file of files) {
      queue.current = queue.current.then(async () => {
        try {
          const photo = await uploadPhoto(siteId, file);
          onPhoto?.(photo);
        } catch (e) {
          setFailures((f) => [...f, `${file.name}: ${(e as Error).message}`]);
        }
        setProgress((p) => ({ ...p, done: p.done + 1 }));
      });
    }
    void queue.current.then(() => queryClient.invalidateQueries({ queryKey: ['media', siteId] }));
  }

  const busy = progress.done < progress.total;
  const status = (
    <>
      {busy && <p className="uploading" role="status">Uploading photo {progress.done + 1} of {progress.total}…</p>}
      {failures.length > 0 && (
        <div className="problem" role="alert">
          <ul>{failures.map((f, i) => <li key={i}>{f}</li>)}</ul>
          <button type="button" onClick={() => setFailures([])}>Dismiss</button>
        </div>
      )}
    </>
  );
  return { upload, busy, status };
}

export function UploadButton({ onFiles, children }: { onFiles: (files: File[]) => void; children: ReactNode }) {
  const input = useRef<HTMLInputElement>(null);
  return (
    <>
      <button type="button" onClick={() => input.current!.click()}>{children}</button>
      <input ref={input} type="file" accept={PHOTO_TYPES} multiple hidden
        onChange={(e) => { onFiles(Array.from(e.target.files ?? [])); e.target.value = ''; }} />
    </>
  );
}

export function DropZone({ onFiles, children }: { onFiles: (files: File[]) => void; children: ReactNode }) {
  const [over, setOver] = useState(false);
  const hasFiles = (e: DragEvent) => e.dataTransfer.types.includes('Files');
  return (
    <div
      className={over ? 'dropzone over' : 'dropzone'}
      onDragOver={(e) => { if (hasFiles(e)) { e.preventDefault(); setOver(true); } }}
      onDragLeave={(e) => { if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setOver(false); }}
      onDrop={(e) => { if (hasFiles(e)) { e.preventDefault(); setOver(false); onFiles(imageFiles(e.dataTransfer)); } }}
    >
      {children}
    </div>
  );
}

export function PhotoGrid({ siteId, onPick, isPicked }: { siteId: string; onPick: (photo: Media) => void; isPicked?: (photo: Media) => boolean }) {
  const photos = useInfiniteQuery({
    queryKey: ['media', siteId],
    queryFn: ({ pageParam }) =>
      call(api.GET('/api/sites/{siteId}/media', { params: { path: { siteId }, query: { Page: pageParam, PageSize: 48 } } })),
    initialPageParam: 1,
    getNextPageParam: (last) => (last.page * last.pageSize < last.total ? last.page + 1 : undefined),
  });
  if (photos.isPending) return <Loading />;
  if (!photos.data) return <Problem error={photos.error} retry={() => void photos.refetch()} />;
  // A photo uploaded between two page loads can show up on both.
  const all = [...new Map(photos.data.pages.flatMap((p) => p.items).map((m) => [m.id, m])).values()];
  if (all.length === 0) return <p className="empty">No photos yet. Drop some here, or use the button above.</p>;
  return (
    <>
      <ul className="photo-grid">
        {all.map((photo) => (
          <li key={photo.id}>
            <button type="button" aria-pressed={isPicked?.(photo)} aria-label={photo.alt || photo.fileName} onClick={() => onPick(photo)}>
              <img src={photo.sizes[0]?.url ?? photo.url} alt="" loading="lazy" />
            </button>
          </li>
        ))}
      </ul>
      {photos.hasNextPage && (
        <button type="button" disabled={photos.isFetchingNextPage} onClick={() => void photos.fetchNextPage()}>Show more</button>
      )}
    </>
  );
}

export function PhotoPicker({ siteId, onClose, onDone }: { siteId: string; onClose: () => void; onDone: (photos: Media[]) => void }) {
  const [picked, setPicked] = useState<Media[]>([]);
  const uploader = useUploader(siteId);
  const upload = (files: File[]) => uploader.upload(files, (photo) => setPicked((p) => [...p, photo]));
  return (
    <Dialog title="Add photos" wide onClose={onClose}>
      <DropZone onFiles={upload}>
        <div className="actions">
          <UploadButton onFiles={upload}>Upload from this device</UploadButton>
          <span className="muted">or choose from your photos</span>
        </div>
        {uploader.status}
        <div className="picker-scroll">
          <PhotoGrid
            siteId={siteId}
            isPicked={(photo) => picked.some((p) => p.id === photo.id)}
            onPick={(photo) => setPicked((p) => (p.some((x) => x.id === photo.id) ? p.filter((x) => x.id !== photo.id) : [...p, photo]))}
          />
        </div>
      </DropZone>
      <div className="actions end">
        <button type="button" className="primary" disabled={picked.length === 0 || uploader.busy} onClick={() => onDone(picked)}>
          {picked.length > 1 ? `Add ${picked.length} photos` : 'Add photo'}
        </button>
      </div>
    </Dialog>
  );
}

export function PhotoDetails({ siteId, photo, onClose, onSaved, canDelete }: {
  siteId: string; photo: Media; onClose: () => void; onSaved?: (photo: Media) => void; canDelete?: boolean;
}) {
  const [alt, setAlt] = useState(photo.alt);
  const queryClient = useQueryClient();
  const params = { path: { siteId, mediaId: photo.id } };
  const finish = () => {
    void queryClient.invalidateQueries({ queryKey: ['media', siteId] });
    onClose();
  };
  const save = useMutation({
    mutationFn: () => call(api.PUT('/api/sites/{siteId}/media/{mediaId}', { params, body: { alt } })),
    onSuccess: (saved) => { onSaved?.(saved); finish(); },
  });
  const remove = useMutation({
    mutationFn: () => call(api.DELETE('/api/sites/{siteId}/media/{mediaId}', { params })),
    onSuccess: finish,
  });
  const busy = save.isPending || remove.isPending;
  return (
    <Dialog title={photo.fileName} onClose={onClose}>
      <form className="stack" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
        <img className="photo-large" src={(photo.sizes[1] ?? photo).url} alt={photo.alt} />
        <Field label="Description" hint="Read aloud to people who cannot see the photo.">
          <textarea value={alt} onChange={(e) => setAlt(e.target.value)} maxLength={300} rows={2} />
        </Field>
        <Problem error={save.error ?? remove.error} />
        <div className="actions">
          <button className="primary" disabled={busy}>Save description</button>
          {canDelete && (
            <button type="button" className="danger" disabled={busy}
              onClick={() => { if (window.confirm('Delete this photo permanently?')) remove.mutate(); }}>
              Delete photo
            </button>
          )}
        </div>
      </form>
    </Dialog>
  );
}
