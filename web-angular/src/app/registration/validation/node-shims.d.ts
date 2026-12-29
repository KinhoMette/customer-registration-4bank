// Minimal Node typings for the vectors spec only (the project has no @types/node).
declare module 'node:fs' {
  export function readFileSync(path: string): Uint8Array;
  export function readFileSync(path: string, encoding: 'utf8'): string;
}
declare module 'node:path' {
  export function resolve(...parts: string[]): string;
}
declare const process: { cwd(): string };
