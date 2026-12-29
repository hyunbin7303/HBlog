import { expect, it } from 'vitest';
import { buildPrompt, isLocalAddress } from './prompt';

const input = { siteName: '우리 집', origin: 'https://api.example.com', apiKey: 'hb_test', wishes: '' };

it('fills in the address, key and name', () => {
  const prompt = buildPrompt(input);
  expect(prompt).toContain('website called "우리 집"');
  expect(prompt).toContain('Address: https://api.example.com/v1\n');
  expect(prompt).toContain('X-Api-Key: hb_test');
  expect(prompt).not.toMatch(/undefined|\[object/);
});

it('uses the person’s wishes when there are any', () => {
  expect(buildPrompt({ ...input, wishes: ' Dark, with big photos ' })).toContain('## What I want\nDark, with big photos\n');
  expect(buildPrompt(input)).toContain('A clean, personal website');
});

it('contains only valid JSON examples', () => {
  const blocks = [...buildPrompt(input).matchAll(/```json\n([\s\S]*?)\n```/g)].map((m) => m[1]!);
  expect(blocks).toHaveLength(4);
  blocks.forEach((b) => expect(() => JSON.parse(b)).not.toThrow());
});

it('knows addresses that online tools cannot reach', () => {
  ['localhost', '127.0.0.1', '192.168.0.4', '172.20.1.1', '[::1]', 'mac.local'].forEach((h) => expect(isLocalAddress(h)).toBe(true));
  ['api.example.com', '172.64.0.1', 'localhost.example.com'].forEach((h) => expect(isLocalAddress(h)).toBe(false));
});
