import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { describe, it, expect, beforeEach } from 'vitest';
import { PageMetaService } from './page-meta.service';
import { OrgConfigService } from './org-config.service';

describe('PageMetaService', () => {
    let service: PageMetaService;
    let doc: Document;
    const config = signal<any>(null);

    beforeEach(() => {
        config.set({ branding: { fullName: 'Example College Alumni', shortName: 'ECA', logoUrl: '/uploads/logo.png' } });
        TestBed.configureTestingModule({
            providers: [{ provide: OrgConfigService, useValue: { config } }]
        });
        service = TestBed.inject(PageMetaService);
        doc = TestBed.inject(DOCUMENT);
        doc.head.querySelectorAll('link[rel="canonical"], script[type="application/ld+json"]').forEach(n => n.remove());
    });

    function canonical(): string | null {
        return doc.head.querySelector('link[rel="canonical"]')?.getAttribute('href') ?? null;
    }

    function jsonLd(): any {
        const nodes = doc.head.querySelectorAll('script[type="application/ld+json"]');
        expect(nodes.length).toBe(1);
        return JSON.parse(nodes[0].textContent ?? '');
    }

    it('canonical follows the current route', () => {
        const origin = doc.location.origin;
        service.update('/news?type=Notice#top');
        expect(canonical()).toBe(`${origin}/news`);

        service.update('/about');
        expect(canonical()).toBe(`${origin}/about`);
        expect(doc.head.querySelectorAll('link[rel="canonical"]').length).toBe(1);
    });

    it('JSON-LD uses the OrgConfig name and logo', () => {
        const origin = doc.location.origin;
        service.update('/');
        const data = jsonLd();
        expect(data['@type']).toBe('AlumniOrganization');
        expect(data.name).toBe('Example College Alumni');
        expect(data.alternateName).toBe('ECA');
        expect(data.url).toBe(`${origin}/`);
        expect(data.logo).toBe(`${origin}/uploads/logo.png`);
    });

    it('keeps an absolute logo address as it is', () => {
        config.set({ branding: { fullName: 'X', shortName: 'X', logoUrl: 'https://cdn.example.org/l.png' } });
        service.update('/');
        expect(jsonLd().logo).toBe('https://cdn.example.org/l.png');
    });

    it('writes no JSON-LD before OrgConfig has loaded', () => {
        config.set(null);
        service.update('/');
        expect(doc.head.querySelector('script[type="application/ld+json"]')).toBeNull();
        expect(canonical()).not.toBeNull();
    });
});
