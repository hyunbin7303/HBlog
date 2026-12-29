import type { components } from './api/public';

type Schemas = components['schemas'];
type Photo = Schemas['PublicPhotoDto'];

export type PromptInput = { siteName: string; origin: string; apiKey: string; wishes: string };

// These are checked against the API's own description, so they cannot show something it does not return.
const example = (origin: string) => {
  const photo: Photo = {
    url: `${origin}/photo-2400.webp`,
    width: 2400,
    height: 1600,
    alt: 'A dog on a beach',
    sizes: [
      { url: `${origin}/photo-480.webp`, width: 480, height: 320 },
      { url: `${origin}/photo-1200.webp`, width: 1200, height: 800 },
      { url: `${origin}/photo-2400.webp`, width: 2400, height: 1600 },
    ],
  };
  const summary: Schemas['PublicEntrySummaryDto'] = {
    slug: 'a-day-at-the-beach',
    title: 'A day at the beach',
    excerpt: 'We finally saw the sea.',
    publishedAt: '2026-05-01T09:30:00Z',
    updatedAt: '2026-05-02T18:00:00Z',
    cover: photo,
    tags: [{ name: 'Travel', slug: 'travel' }],
  };
  const list: Schemas['PagedDtoOfPublicEntrySummaryDto'] = { items: [summary], total: 1, page: 1, pageSize: 20 };
  const entry: Schemas['PublicEntryDto'] = {
    ...summary,
    html: '<p>We left <strong>early</strong>.</p>',
    markdown: 'We left **early**.',
    items: [
      { kind: 'photo', caption: 'Our dog', photo, video: null },
      {
        kind: 'video',
        caption: '',
        photo: null,
        video: { provider: 'YouTube', url: 'https://www.youtube.com/watch?v=VIDEO_ID', embedUrl: 'https://www.youtube-nocookie.com/embed/VIDEO_ID' },
      },
    ],
  };
  const site: Schemas['PublicSiteDto'] = { name: 'My site', slug: 'my-site' };
  const tags: Schemas['PublicTagDto'][] = [{ name: 'Travel', slug: 'travel', postCount: 3, galleryCount: 1 }];
  return { list, entry, site, tags };
};

const json = (value: unknown) => '```json\n' + JSON.stringify(value, null, 2) + '\n```';

/** Everything an AI tool needs to build the website, even if it cannot open links. */
export function buildPrompt({ siteName, origin, apiKey, wishes }: PromptInput): string {
  const { list, entry, site, tags } = example('https://media.example.com');
  // The example repeats the photo; one full copy is enough to learn its shape.
  const shortEntry = { ...entry, cover: 'same shape as in the list, or null', items: entry.items.map((i) => (i.photo ? { ...i, photo: 'same shape as cover' } : i)) };

  return `Build a website called "${siteName}".

## What I want
${wishes.trim() || 'A clean, personal website. Choose a style that suits photos and longer texts.'}

Pages, each with its own address that still works after a refresh:
- Home: the latest posts and galleries
- All posts, with a way to reach older ones and to filter by tag
- A single post
- All galleries
- A single gallery
- A friendly "not found" page

## Where the content comes from
I write posts and galleries in a separate tool. The website only reads them from the API below. New content must appear without changing the website, so do not copy content into the code. Do not build a login, an editor or a database.

- Address: ${origin}/v1
- Send this header with every request: X-Api-Key: ${apiKey}
- The key can only read published content. It is meant to be public, so it may be in browser code.
- Only GET requests. They work from browsers and from servers.

| Request | Returns |
|---|---|
| GET /site | Name of the site |
| GET /posts | Posts, newest first, without their text |
| GET /posts/{slug} | One post |
| GET /galleries | Galleries, newest first, without their photos |
| GET /galleries/{slug} | One gallery |
| GET /tags | Tags in use |

/posts and /galleries accept these optional parameters: page (starts at 1), pageSize (default 20, at most 100), tag (a tag's slug) and search (text in the title).

GET /posts and GET /galleries:
${json(list)}

GET /posts/{slug} and GET /galleries/{slug}:
${json(shortEntry)}

GET /site:
${json(site)}

GET /tags:
${json(tags)}

## Rules for showing it
- "html" is already safe. Insert it as HTML, not as text, and style the elements it can contain: headings, paragraphs, lists, quotes, code, tables and images. Keep images inside the page width.
- "items" are photos and videos that are NOT part of "html". Show them too, in the given order: below the text of a post, and as the main content of a gallery. "kind" is "photo" or "video", and the other field is null.
- Photos: use "sizes" for srcset, set width and height, and use "alt" as the alt text. Let visitors open gallery photos in a large view.
- Videos: put "embedUrl" in an iframe with a 16:9 shape that allows fullscreen.
- "cover" can be null. "excerpt", "caption", "alt", "html", "items" and "tags" can be empty. The page must look right without them.
- Slugs can contain letters of any alphabet, such as Korean. Use encodeURIComponent when you put one in an address, and decode it exactly once when you read it back.
- Dates are in UTC. Show them in the visitor's own format.
- There are more pages while page * pageSize is less than total.
- Errors are JSON with a "detail" text that says what is wrong. For status 404 show the "not found" page. For anything else show a short, friendly message and write "detail" to the browser console.
- Load each thing once per page view and never retry in a loop. New content can take a minute to appear.

## Quality
- Works well on phones, with a keyboard and with a screen reader.
- Every page has its own title in the browser tab.
- Shows a loading state, and a friendly message when nothing is published yet.

Machine-readable API description, if you can open links: ${origin}/openapi/public.json

## When you are done
I am not a developer. Explain step by step how to see the website on my computer and how to put it online. Remind me that if my content tool has a list of allowed websites, I need to add the new address there.
`;
}

/** Whether only this computer, or its own network, can open the address. */
export const isLocalAddress = (hostname: string) =>
  /^(localhost$|127\.|10\.|192\.168\.|172\.(1[6-9]|2\d|3[01])\.|\[)/.test(hostname) || hostname.endsWith('.local');
