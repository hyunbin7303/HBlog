export type Video = { url: string; provider: string; thumbnail: string | null };

const YOUTUBE =
  /^(?:https?:\/\/)?(?:(?:www\.|m\.|music\.)?youtube(?:-nocookie)?\.com\/(?:watch\?(?:[^#\s]*&)?v=|(?:shorts|embed|live)\/)|youtu\.be\/)([\w-]{11})(?:[?&#/]\S*)?$/i;
const VIMEO = /^(?:https?:\/\/)?(?:www\.)?(?:vimeo\.com\/\d{1,15}|player\.vimeo\.com\/video\/\d{1,15})(?:[/?#]\S*)?$/i;

/** A quick check while typing. The API has the final say. */
export function readVideo(input: string): Video | null {
  const url = input.trim();
  const id = YOUTUBE.exec(url)?.[1];
  if (id) return { url, provider: 'YouTube', thumbnail: `https://i.ytimg.com/vi/${id}/mqdefault.jpg` };
  return VIMEO.test(url) ? { url, provider: 'Vimeo', thumbnail: null } : null;
}
