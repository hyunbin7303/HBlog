import type { Editor } from '@tiptap/core';
import { EditorContent, useEditor, useEditorState } from '@tiptap/react';
import { useRef, useState, type ReactNode } from 'react';
import type { Media } from '../api/client';
import { extensions, needsMarkdownMode, looksLikeMarkdown, tidy } from '../markdown';
import { imageFiles, PhotoPicker, useUploader } from './photos';
import { Dialog, Field } from './ui';

type Props = { siteId: string; initial: string; onChange: (markdown: string) => void };

/** Looks like a word processor and saves Markdown. */
export function RichText({ siteId, initial, onChange }: Props) {
  const [content, setContent] = useState(initial);
  const [asMarkdown, setAsMarkdown] = useState(() => needsMarkdownMode(initial));

  const change = (markdown: string) => {
    setContent(markdown);
    onChange(markdown);
  };

  function toggle() {
    if (asMarkdown && needsMarkdownMode(content) && !window.confirm('The visual editor cannot keep the HTML tags or linked photos in this text. They are lost once you edit it. Continue?')) return;
    setAsMarkdown(!asMarkdown);
  }
  const switcher = <button type="button" className="quiet" onClick={toggle}>{asMarkdown ? 'Visual editor' : 'Markdown'}</button>;

  return asMarkdown ? (
    <div className="rich-text">
      <div className="toolbar"><span className="muted">Markdown</span><span className="spacer" />{switcher}</div>
      <textarea className="source" aria-label="Text" value={content} onChange={(e) => change(e.target.value)} spellCheck={false} />
    </div>
  ) : (
    <Visual siteId={siteId} initial={content} onChange={change} switcher={switcher}
      onNeedsMarkdown={(markdown) => { change(markdown); setAsMarkdown(true); }} />
  );
}

function Visual({ siteId, initial, onChange, switcher, onNeedsMarkdown }: Props & { switcher: ReactNode; onNeedsMarkdown: (markdown: string) => void }) {
  const uploader = useUploader(siteId);
  const [dialog, setDialog] = useState<'photos' | 'link' | 'alt' | null>(null);
  // How the untouched text is written back. Opening an entry must not count as editing it.
  const untouched = useRef('');

  const editor = useEditor({
    extensions,
    content: initial,
    contentType: 'markdown',
    editorProps: {
      attributes: { 'aria-label': 'Text', role: 'textbox', 'aria-multiline': 'true' },
      handlePaste: (_, event) => {
        const data = event.clipboardData;
        const files = imageFiles(data);
        const text = data?.getData('text/plain') ?? '';
        if (files.length > 0 && !text) {
          uploader.upload(files, insertPhoto);
          return true;
        }
        // Code editors put their own colouring next to the text they copy.
        const formatted = data?.types.includes('text/html') && !data.types.includes('vscode-editor-data');
        if (!formatted && looksLikeMarkdown(text) && !editorRef.current?.isActive('codeBlock')) {
          if (editorRef.current?.isEmpty && needsMarkdownMode(text)) onNeedsMarkdown(text);
          else editorRef.current?.commands.insertContent(text, { contentType: 'markdown' });
          return true;
        }
        return false;
      },
      handleDrop: (view, event, _slice, moved) => {
        const files = moved ? [] : imageFiles(event.dataTransfer);
        if (files.length === 0) return false;
        event.preventDefault();
        const pos = view.posAtCoords({ left: event.clientX, top: event.clientY })?.pos;
        if (pos !== undefined) editorRef.current?.commands.setTextSelection(pos);
        uploader.upload(files, insertPhoto);
        return true;
      },
    },
    onCreate: ({ editor }) => { untouched.current = tidy(editor.getMarkdown()); },
    onUpdate: ({ editor }) => {
      const markdown = tidy(editor.getMarkdown());
      onChange(markdown === untouched.current ? initial : markdown);
    },
  });
  const editorRef = useRef<Editor | null>(null);
  editorRef.current = editor;

  function insertPhoto(photo: Media) {
    const current = editorRef.current;
    if (!current || current.isDestroyed) return;
    // After the selection, so a selected photo or word is not replaced.
    current.commands.insertContentAt(current.state.selection.to, { type: 'image', attrs: { src: photo.url, alt: photo.alt } });
  }

  return (
    <div className="rich-text">
      <Toolbar editor={editor} onDialog={setDialog} switcher={switcher} />
      {uploader.status}
      <EditorContent editor={editor} className="prose" />
      {dialog === 'photos' && (
        <PhotoPicker siteId={siteId} onClose={() => setDialog(null)} onDone={(photos) => { photos.forEach(insertPhoto); setDialog(null); }} />
      )}
      {dialog === 'link' && (
        <TextDialog title="Link" label="Web address" type="url" initial={editor.getAttributes('link').href ?? 'https://'} onClose={() => setDialog(null)}
          onRemove={editor.isActive('link') ? () => editor.chain().focus().extendMarkRange('link').unsetLink().run() : undefined}
          onSave={(href) => {
            if (editor.state.selection.empty && !editor.isActive('link'))
              editor.chain().focus().insertContent({ type: 'text', text: href, marks: [{ type: 'link', attrs: { href } }] }).run();
            else editor.chain().focus().extendMarkRange('link').setLink({ href }).run();
          }} />
      )}
      {dialog === 'alt' && (
        <TextDialog title="Photo description" label="Description" hint="Read aloud to people who cannot see the photo."
          initial={editor.getAttributes('image').alt ?? ''} onClose={() => setDialog(null)}
          onSave={(alt) => editor.chain().focus().updateAttributes('image', { alt }).run()} />
      )}
    </div>
  );
}

function Toolbar({ editor, onDialog, switcher }: { editor: Editor; onDialog: (d: 'photos' | 'link' | 'alt') => void; switcher: ReactNode }) {
  const on = useEditorState({
    editor,
    selector: ({ editor: e }) => ({
      bold: e.isActive('bold'), italic: e.isActive('italic'), link: e.isActive('link'), image: e.isActive('image'),
      bullets: e.isActive('bulletList'), numbers: e.isActive('orderedList'), quote: e.isActive('blockquote'),
      heading: e.isActive('heading', { level: 2 }) ? 2 : e.isActive('heading', { level: 3 }) ? 3 : e.isActive('heading') ? 1 : 0,
      canUndo: e.can().undo(), canRedo: e.can().redo(),
    }),
  });
  const button = (label: string, active: boolean, run: () => void, title = label) => (
    <button type="button" aria-pressed={active} aria-label={title} title={title} onMouseDown={(e) => e.preventDefault()} onClick={run}>{label}</button>
  );
  const chain = () => editor.chain().focus();
  return (
    <div className="toolbar" role="toolbar" aria-label="Formatting">
      <select aria-label="Text style" value={on.heading} onChange={(e) => {
        const level = Number(e.target.value);
        if (level === 0) chain().setParagraph().run();
        else chain().setHeading({ level: level as 1 | 2 | 3 }).run();
      }}>
        <option value={0}>Text</option>
        <option value={1} hidden={on.heading !== 1}>Other heading</option>
        <option value={2}>Heading</option>
        <option value={3}>Subheading</option>
      </select>
      {button('B', on.bold, () => chain().toggleBold().run(), 'Bold')}
      {button('I', on.italic, () => chain().toggleItalic().run(), 'Italic')}
      {button('Link', on.link, () => onDialog('link'))}
      {button('• List', on.bullets, () => chain().toggleBulletList().run(), 'Bullet list')}
      {button('1. List', on.numbers, () => chain().toggleOrderedList().run(), 'Numbered list')}
      {button('Quote', on.quote, () => chain().toggleBlockquote().run())}
      {button('Photo', false, () => onDialog('photos'), 'Insert photos')}
      {on.image && button('Describe photo', false, () => onDialog('alt'))}
      <span className="spacer" />
      <button type="button" disabled={!on.canUndo} onClick={() => chain().undo().run()}>Undo</button>
      <button type="button" disabled={!on.canRedo} onClick={() => chain().redo().run()}>Redo</button>
      {switcher}
    </div>
  );
}

function TextDialog({ title, label, hint, type = 'text', initial, onSave, onRemove, onClose }: {
  title: string; label: string; hint?: string; type?: string; initial: string; onSave: (value: string) => void; onRemove?: () => void; onClose: () => void;
}) {
  const [value, setValue] = useState(initial);
  return (
    <Dialog title={title} onClose={onClose}>
      <form className="stack" onSubmit={(e) => { e.preventDefault(); onSave(value.trim()); onClose(); }}>
        <Field label={label} hint={hint}>
          <input type={type} value={value} onChange={(e) => setValue(e.target.value)} required={type === 'url'} pattern={type === 'url' ? 'https?://.+' : undefined} autoFocus />
        </Field>
        <div className="actions">
          <button className="primary">Save</button>
          {onRemove && <button type="button" onClick={() => { onRemove(); onClose(); }}>Remove link</button>}
        </div>
      </form>
    </Dialog>
  );
}
