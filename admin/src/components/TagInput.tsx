import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { api, call } from '../api/client';
import { Field } from './ui';

export function TagInput({ siteId, tags, onChange }: { siteId: string; tags: string[]; onChange: (tags: string[]) => void }) {
  const [text, setText] = useState('');
  const known = useQuery({
    queryKey: ['tags', siteId],
    queryFn: () => call(api.GET('/api/sites/{siteId}/tags', { params: { path: { siteId } } })),
  });
  const has = (name: string) => tags.some((t) => t.toLowerCase() === name.toLowerCase());

  function add(input: string) {
    const added = input.split(',').map((t) => t.trim()).filter((t, i, all) => t && !has(t) && all.indexOf(t) === i);
    if (added.length > 0) onChange([...tags, ...added]);
    setText('');
  }

  return (
    <div>
      <Field label="Tags" hint="Press Enter after each one.">
        <input value={text} maxLength={50} list="known-tags"
          onChange={(e) => (e.target.value.includes(',') ? add(e.target.value) : setText(e.target.value))}
          onKeyDown={(e) => {
            // Enter also finishes a syllable while typing Korean; that one is not ours.
            if (e.key === 'Enter' && !e.nativeEvent.isComposing) { e.preventDefault(); add(text); }
          }}
          onBlur={() => add(text)} />
      </Field>
      <datalist id="known-tags">{known.data?.filter((t) => !has(t.name)).map((t) => <option key={t.id} value={t.name} />)}</datalist>
      <ul className="tags">
        {tags.map((tag) => (
          <li key={tag}>{tag}<button type="button" aria-label={`Remove tag ${tag}`} onClick={() => onChange(tags.filter((t) => t !== tag))}>×</button></li>
        ))}
      </ul>
    </div>
  );
}
