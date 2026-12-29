import { Editor } from '@tiptap/core';
import { describe, expect, it } from 'vitest';
import { extensions, needsMarkdownMode, looksLikeMarkdown, tidy } from './markdown';
import { readVideo } from './video';

const roundTrip = (markdown: string) => {
  const editor = new Editor({ extensions, content: markdown, contentType: 'markdown' });
  // Throws if the text was read into a structure the editor cannot work with.
  editor.state.doc.check();
  const result = tidy(editor.getMarkdown());
  editor.destroy();
  return result;
};

describe('the visual editor keeps', () => {
  it.each([
    ['headings and text', '# Title\n\nSome **bold**, *italic*, ~~gone~~ and `code`.'],
    ['Korean', '## 안녕하세요\n\n**굵은 글씨**와 *기울임* 그리고 [링크](https://example.com/한글).'],
    ['bullet lists', '- one\n- two\n  - nested\n- three'],
    ['numbered lists', '1. one\n2. two'],
    ['task lists', '- [ ] to do\n- [x] done'],
    ['quotes', '> Quoted\n>\n> Twice'],
    ['code blocks', '```js\nconst a = "<b>" * 2;\n```'],
    ['photos', '![A cat](https://media.example.com/a/2400.webp)'],
    ['photos inside text', 'Before ![](https://media.example.com/a.webp) after'],
    ['photos between text', 'Before\n\n![](https://media.example.com/a.webp)\n\nAfter'],
    ['photos in quotes', '> ![](https://media.example.com/a.webp)'],
    ['photos in lists', '- ![](https://media.example.com/a.webp)\n- two'],
    ['dividers', 'a\n\n---\n\nb'],
    ['line breaks', 'one  \ntwo'],
  ])('%s', (_, markdown) => expect(roundTrip(markdown)).toBe(markdown));

  it('tables', () => {
    const result = roundTrip('| a | b |\n| --- | --- |\n| 1 | **2** |');
    expect(result.replace(/ +/g, ' ').replace(/-+/g, '-')).toBe('| a | b |\n| - | - |\n| 1 | **2** |');
  });

  it.each(['2 * 3 * 4 and snake_case_name', 'a < b & c > d', '# not [a] (link)', '1\\. not a list', 'tom & jerry &amp; co'])(
    'the same text after repeated saves: %s',
    (text) => {
      const once = roundTrip(text);
      expect(roundTrip(once)).toBe(once);
    },
  );
});

it('never keeps script links', () => {
  const editor = new Editor({ extensions, content: '[x](javascript:alert(1))', contentType: 'markdown' });
  expect(editor.getHTML()).not.toContain('javascript:');
});

it('spots what the visual editor cannot keep', () => {
  expect(needsMarkdownMode('<p align="center">hi</p>')).toBe(true);
  expect(needsMarkdownMode('line<br>break')).toBe(true);
  expect(needsMarkdownMode('[![badge](https://example.com/b.png)](https://example.com)')).toBe(true);
  expect(needsMarkdownMode('`<b>` and <https://example.com> and 1 < 2 > 0')).toBe(false);
  expect(needsMarkdownMode('```html\n<b>x</b>\n```')).toBe(false);
});

it('recognises pasted Markdown', () => {
  expect(looksLikeMarkdown('# Hello\nworld')).toBe(true);
  expect(looksLikeMarkdown('Just a sentence. #tag 3.5')).toBe(false);
});

it('reads video links', () => {
  expect(readVideo('https://youtu.be/dQw4w9WgXcQ?si=x')?.provider).toBe('YouTube');
  expect(readVideo('https://www.youtube.com/watch?app=desktop&v=dQw4w9WgXcQ')?.thumbnail).toContain('dQw4w9WgXcQ');
  expect(readVideo('https://vimeo.com/123456/abcdef')?.provider).toBe('Vimeo');
  expect(readVideo('https://example.com/video')).toBeNull();
});
