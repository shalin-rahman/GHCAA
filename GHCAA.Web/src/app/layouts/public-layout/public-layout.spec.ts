import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Component, signal } from '@angular/core';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { AppFooter } from '../../common/footer/footer';
import { PublicLayout } from './public-layout';
import { AuthService } from '../../core/services/auth.service';
import { OrgConfigService } from '../../core/services/org-config.service';
import { ThemeService } from '../../core/services/theme.service';
import { PageMetaService } from '../../core/services/page-meta.service';

@Component({ selector: 'app-footer', standalone: true, template: '' })
class StubFooter {}

describe('PublicLayout', () => {
    let fixture: ComponentFixture<PublicLayout>;
    const isAuthenticated = signal(false);
    const pageMeta = { update: vi.fn() };

    beforeEach(async () => {
        isAuthenticated.set(false);
        pageMeta.update.mockClear();
        await TestBed.configureTestingModule({
            imports: [PublicLayout],
            providers: [
                provideRouter([]),
                { provide: AuthService, useValue: { isAuthenticated, currentUser: signal(null) } },
                {
                    provide: OrgConfigService,
                    useValue: {
                        config: signal({ branding: { shortName: 'ECA', fullName: 'Example College Alumni', logoUrl: '' } }),
                        isFeatureEnabled: () => true
                    }
                },
                { provide: ThemeService, useValue: { activeSpecialTheme: signal(null), theme: signal('light'), toggleTheme: vi.fn() } },
                { provide: PageMetaService, useValue: pageMeta }
            ]
        })
            // The real footer needs most of OrgConfigService; this spec is about the header.
            .overrideComponent(PublicLayout, { remove: { imports: [AppFooter] }, add: { imports: [StubFooter] } })
            .compileComponents();
    });

    function joinLink(): HTMLAnchorElement | null {
        return fixture.nativeElement.querySelector('a.nav-join');
    }

    it('shows Join when signed out', () => {
        fixture = TestBed.createComponent(PublicLayout);
        fixture.detectChanges();
        expect(joinLink()).not.toBeNull();
        expect(joinLink()!.getAttribute('routerLink') ?? joinLink()!.getAttribute('href')).toContain('/register');
    });

    it('hides Join when signed in', () => {
        isAuthenticated.set(true);
        fixture = TestBed.createComponent(PublicLayout);
        fixture.detectChanges();
        expect(joinLink()).toBeNull();
    });

    it('writes page meta once OrgConfig is there', () => {
        fixture = TestBed.createComponent(PublicLayout);
        fixture.detectChanges();
        TestBed.flushEffects();
        expect(pageMeta.update).toHaveBeenCalled();
    });
});
