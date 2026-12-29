import { useState } from 'react';
import type { Media } from '../api/client';
import { DropZone, PhotoDetails, PhotoGrid, UploadButton, useUploader } from '../components/photos';
import { useSite } from './SiteLayout';

export function PhotosPage() {
  const site = useSite();
  const uploader = useUploader(site.id);
  const [open, setOpen] = useState<Media | null>(null);
  return (
    <DropZone onFiles={(files) => uploader.upload(files)}>
      <div className="page-head">
        <h1>Photos</h1>
        <UploadButton onFiles={(files) => uploader.upload(files)}>Upload photos</UploadButton>
      </div>
      <p className="muted">Location and camera details are removed. Photos are resized for the web, so keep your originals.</p>
      {uploader.status}
      <PhotoGrid siteId={site.id} onPick={setOpen} />
      {open && <PhotoDetails siteId={site.id} photo={open} canDelete onClose={() => setOpen(null)} />}
    </DropZone>
  );
}
