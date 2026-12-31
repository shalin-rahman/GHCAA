import { Route } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { authGuard } from './core/guards/auth.guard';
import { routes } from './app.routes';

const publicPages = routes.find((route) => route.path === '' && route.children?.some((child) => child.path === 'about'));

describe('Public site routes', () => {
    // Page → what FR-46 asks the public site to give.
    const pages: [string, string][] = [
        ['', 'home page with the office holders'],
        ['about', 'purpose of the Association'],
        ['news', 'published news and notices'],
        ['constitution', 'constitution'],
        ['elections', 'election information'],
        ['gallery', 'gallery'],
        ['register', 'membership application'],
    ];

    it('FR-46: the parent of the public pages has no guard', () => {
        expect(publicPages).toBeDefined();
        expect(publicPages!.canActivate ?? []).toEqual([]);
        expect(publicPages!.canActivateChild ?? []).toEqual([]);
    });

    it.each(pages)('FR-46: "/%s" (%s) opens without signing in', (path) => {
        const page = publicPages!.children!.find((child: Route) => child.path === path);
        expect(page, `no public page at /${path}`).toBeDefined();
        expect(page!.redirectTo).toBeUndefined();
        expect(page!.canActivate ?? []).not.toContain(authGuard);
    });
});
