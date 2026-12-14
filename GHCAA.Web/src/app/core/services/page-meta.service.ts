import { Injectable, inject } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { OrgConfigService } from './org-config.service';

// Canonical link and JSON-LD are written at run time so the same build serves any host and any
// institution. index.html must not carry fixed copies of either.
@Injectable({ providedIn: 'root' })
export class PageMetaService {
    private readonly doc = inject(DOCUMENT);
    private readonly orgConfig = inject(OrgConfigService);

    update(url: string): void {
        const origin = this.doc.location.origin;
        const path = url.split(/[?#]/)[0] || '/';
        this.setCanonical(`${origin}${path}`);
        this.setJsonLd(origin);
    }

    private setCanonical(href: string): void {
        let link = this.doc.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
        if (!link) {
            link = this.doc.createElement('link');
            link.rel = 'canonical';
            this.doc.head.appendChild(link);
        }
        link.href = href;
    }

    private setJsonLd(origin: string): void {
        const branding = this.orgConfig.config()?.branding;
        let script = this.doc.head.querySelector<HTMLScriptElement>('script[type="application/ld+json"]');
        if (!branding?.fullName) {
            script?.remove();
            return;
        }
        if (!script) {
            script = this.doc.createElement('script');
            script.type = 'application/ld+json';
            this.doc.head.appendChild(script);
        }
        const data: Record<string, string> = {
            '@context': 'https://schema.org',
            '@type': 'AlumniOrganization',
            name: branding.fullName,
            url: `${origin}/`
        };
        if (branding.shortName) data['alternateName'] = branding.shortName;
        if (branding.logoUrl) data['logo'] = new URL(branding.logoUrl, `${origin}/`).href;
        script.textContent = JSON.stringify(data);
    }
}
