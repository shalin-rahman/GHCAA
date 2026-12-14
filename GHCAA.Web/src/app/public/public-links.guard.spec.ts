import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { describe, expect, it } from 'vitest';

// Visitors cannot open portal pages, so a portal link on a public page only shows them sign-in.
// Vitest runs from GHCAA.Web.
const roots = ['src/app/public', 'src/app/layouts/public-layout'].map(p => resolve(process.cwd(), p));

function htmlFiles(dir: string): string[] {
    return readdirSync(dir).flatMap(name => {
        const path = join(dir, name);
        if (statSync(path).isDirectory()) return htmlFiles(path);
        return name.endsWith('.html') ? [path] : [];
    });
}

export function portalLinks(html: string): string[] {
    return [...html.matchAll(/(?:routerLink|href)\s*=\s*["'](\/portal[^"']*)["']/g)]
        .map(m => m[1]);
}

describe('public link guard', () => {
    it('public templates hold no portal link', () => {
        const offenders = roots.flatMap(htmlFiles).flatMap(file =>
            portalLinks(readFileSync(file, 'utf8')).map(link => `${relative(process.cwd(), file)}: ${link}`));
        expect(offenders).toEqual([]);
    });

    it('finds a portal link written either way', () => {
        expect(portalLinks('<a routerLink="/portal/news">x</a><a href=\'/portal/jobs\'>y</a>'))
            .toEqual(['/portal/news', '/portal/jobs']);
        expect(portalLinks('<a routerLink="/news">x</a><a routerLink="/login">y</a>')).toEqual([]);
    });

    // PageMetaService writes the canonical link and JSON-LD; the author tag stays (owner, 2026-11-17).
    it('index.html names no fixed host and keeps the author tag', () => {
        const html = readFileSync(resolve(process.cwd(), 'src/index.html'), 'utf8');
        expect(html).not.toMatch(/https?:\/\/[^"'\s]*onrender\.com/);
        expect(html).not.toMatch(/rel=["']canonical["']/);
        expect(html).not.toContain('application/ld+json');
        expect(html).toMatch(/<meta\s+name=["']author["']/);
    });
});
