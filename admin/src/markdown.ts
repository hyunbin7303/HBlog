import type { AnyExtension } from '@tiptap/core';
import Image from '@tiptap/extension-image';
import { TaskItem, TaskList } from '@tiptap/extension-list';
import Paragraph from '@tiptap/extension-paragraph';
import { TableKit } from '@tiptap/extension-table';
import { Placeholder } from '@tiptap/extensions';
import { Markdown } from '@tiptap/markdown';
import StarterKit from '@tiptap/starter-kit';

// Tiptap reads a photo on its own line as a block, but photos here are part of the text.
const ParagraphAroundPhotos = Paragraph.extend({
  parseMarkdown(token, helpers) {
    return token.tokens?.length === 1 && token.tokens[0]?.type === 'image'
      ? helpers.createNode('paragraph', undefined, helpers.parseInline(token.tokens))
      : this.parent!(token, helpers);
  },
});

export const extensions: AnyExtension[] = [
  // Markdown has no underline.
  StarterKit.configure({ underline: false, paragraph: false, link: { openOnClick: false, defaultProtocol: 'https' } }),
  ParagraphAroundPhotos,
  Image.configure({ inline: true }),
  TableKit,
  TaskList,
  TaskItem.configure({ nested: true }),
  Placeholder.configure({ placeholder: 'Write here, or paste text. You can drop photos in too.' }),
  Markdown,
];

/** Drops the blank lines around the text, which are only there to type into. */
export const tidy = (markdown: string) => markdown.replace(/^\n+|(?:\s|&nbsp;|\u00a0)+$/g, '');

/** The visual editor would drop HTML tags and links around photos, so text with those opens as Markdown. */
export function needsMarkdownMode(markdown: string) {
  const text = markdown.replace(/^(```|~~~)[\s\S]*?^\1/gm, '').replace(/`[^`\n]*`/g, '');
  return /\[!\[|<(?:!--|\/?[a-z][a-z0-9-]*(?:\s[^<>]*)?\/?>)/i.test(text);
}

/** Whether plain text being pasted was written as Markdown, such as a README. */
export const looksLikeMarkdown = (text: string) =>
  /^#{1,6}\s\S|^\s*[-*+]\s\S|^\s*\d+\.\s\S|^>\s|^```|!?\[[^\]\n]*\]\([^)\n]+\)|\*\*[^*\n]+\*\*/m.test(text);
