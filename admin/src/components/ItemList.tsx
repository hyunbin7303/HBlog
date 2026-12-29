import { closestCenter, DndContext, KeyboardSensor, PointerSensor, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core';
import { arrayMove, SortableContext, sortableKeyboardCoordinates, useSortable, verticalListSortingStrategy } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import { useState } from 'react';
import type { Media } from '../api/client';
import { readVideo } from '../video';
import { DropZone, PhotoDetails, PhotoPicker, useUploader } from './photos';
import { Field } from './ui';

export type Item = { key: string; photo?: Media; videoUrl?: string; caption: string };
type Update = (change: (items: Item[]) => Item[]) => void;

export const newKey = () => Math.random().toString(36).slice(2);
const fromPhoto = (photo: Media): Item => ({ key: newKey(), photo, caption: '' });

/** The ordered photos and videos of an entry. */
export function ItemList({ siteId, items, onChange }: { siteId: string; items: Item[]; onChange: Update }) {
  const [picking, setPicking] = useState(false);
  const [describing, setDescribing] = useState<Media | null>(null);
  const [video, setVideo] = useState('');
  const uploader = useUploader(siteId);
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 4 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  );
  const foundVideo = readVideo(video);

  const add = (added: Item[]) => onChange((all) => [...all, ...added]);
  const patch = (key: string, change: Partial<Item>) => onChange((all) => all.map((i) => (i.key === key ? { ...i, ...change } : i)));

  function onDragEnd({ active, over }: DragEndEvent) {
    if (over && active.id !== over.id)
      onChange((all) => arrayMove(all, all.findIndex((i) => i.key === active.id), all.findIndex((i) => i.key === over.id)));
  }
  function addVideo() {
    if (!foundVideo) return;
    add([{ key: newKey(), videoUrl: foundVideo.url, caption: '' }]);
    setVideo('');
  }

  return (
    <DropZone onFiles={(files) => uploader.upload(files, (photo) => add([fromPhoto(photo)]))}>
      <DndContext sensors={sensors} collisionDetection={closestCenter} onDragEnd={onDragEnd}>
        <SortableContext items={items.map((i) => i.key)} strategy={verticalListSortingStrategy}>
          <ul className="items">
            {items.map((item) => (
              <Row key={item.key} item={item} onCaption={(caption) => patch(item.key, { caption })}
                onDescribe={() => setDescribing(item.photo!)}
                onRemove={() => onChange((all) => all.filter((i) => i.key !== item.key))} />
            ))}
          </ul>
        </SortableContext>
      </DndContext>
      {uploader.status}
      <div className="add-items">
        <button type="button" onClick={() => setPicking(true)}>Add photos</button>
        <div className="add-video">
          <Field label="YouTube or Vimeo link">
            <input value={video} inputMode="url" placeholder="https://youtu.be/…" onChange={(e) => setVideo(e.target.value)}
              onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); addVideo(); } }} />
          </Field>
          <button type="button" disabled={!foundVideo} onClick={addVideo}>Add video</button>
        </div>
        {video.trim() && !foundVideo && <small role="status">Paste the link to a single YouTube or Vimeo video.</small>}
      </div>
      {picking && (
        <PhotoPicker siteId={siteId} onClose={() => setPicking(false)} onDone={(photos) => { add(photos.map(fromPhoto)); setPicking(false); }} />
      )}
      {describing && (
        <PhotoDetails siteId={siteId} photo={describing} onClose={() => setDescribing(null)}
          onSaved={(saved) => onChange((all) => all.map((i) => (i.photo?.id === saved.id ? { ...i, photo: saved } : i)))} />
      )}
    </DropZone>
  );
}

function Row({ item, onCaption, onDescribe, onRemove }: { item: Item; onCaption: (caption: string) => void; onDescribe: () => void; onRemove: () => void }) {
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, transform, transition, isDragging } = useSortable({ id: item.key });
  const video = item.videoUrl ? readVideo(item.videoUrl) : null;
  const name = item.photo ? item.photo.alt || item.photo.fileName : `${video?.provider ?? ''} video`;
  const thumbnail = item.photo ? (item.photo.sizes[0]?.url ?? item.photo.url) : video?.thumbnail;
  return (
    <li ref={setNodeRef} style={{ transform: CSS.Translate.toString(transform), transition }} className={isDragging ? 'dragging' : undefined}>
      <button type="button" className="handle" ref={setActivatorNodeRef} {...attributes} {...listeners} aria-label={`Move ${name}`} title="Drag to reorder">⠿</button>
      {thumbnail ? <img src={thumbnail} alt="" /> : <span className="no-cover">Video</span>}
      <div className="item-text">
        <input aria-label={`Caption for ${name}`} placeholder="Caption" maxLength={300} value={item.caption} onChange={(e) => onCaption(e.target.value)} />
        {item.photo ? (
          <button type="button" className="quiet" onClick={onDescribe}>{item.photo.alt ? 'Edit description' : 'Add description'}</button>
        ) : (
          <a href={item.videoUrl?.replace(/^(?!https?:\/\/)/i, 'https://')} target="_blank" rel="noreferrer">Watch on {video?.provider ?? 'its site'}</a>
        )}
      </div>
      <button type="button" className="quiet" aria-label={`Remove ${name}`} onClick={onRemove}>Remove</button>
    </li>
  );
}
