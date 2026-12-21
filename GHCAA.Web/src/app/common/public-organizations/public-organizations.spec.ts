import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { signal, WritableSignal } from '@angular/core';
import { of, throwError } from 'rxjs';
import { PublicOrganizationsComponent } from './public-organizations';
import { NetworkingService } from '../../core/services/networking.service';
import { OrgConfigService } from '../../core/services/org-config.service';
import { AuthService } from '../../core/services/auth.service';

describe('PublicOrganizationsComponent', () => {
    let enabled: WritableSignal<boolean>;
    let signedIn: WritableSignal<boolean>;
    let networking: { getPublicOrganizations: ReturnType<typeof vi.fn> };

    const rows = [
        { name: 'City Hospital', sector: 'Health', location: 'Dhaka', memberCount: 3 },
        { name: 'Acme Ltd', memberCount: 1 }
    ];

    async function render(limit?: number) {
        await TestBed.configureTestingModule({
            imports: [PublicOrganizationsComponent],
            providers: [
                provideRouter([]),
                { provide: NetworkingService, useValue: networking },
                { provide: OrgConfigService, useValue: { isFeatureEnabled: (key: string) => key === 'enablePublicOrganizations' && enabled() } },
                { provide: AuthService, useValue: { isAuthenticated: signedIn } }
            ]
        }).compileComponents();
        const fixture = TestBed.createComponent(PublicOrganizationsComponent);
        if (limit) fixture.componentRef.setInput('limit', limit);
        fixture.detectChanges();
        return fixture;
    }

    beforeEach(() => {
        enabled = signal(true);
        signedIn = signal(false);
        networking = { getPublicOrganizations: vi.fn().mockReturnValue(of(rows)) };
    });

    // FR-05: anonymous visitors see employers and counts; the count leads to the members-only list.
    it('lists employers with a count that links to the portal organisations view', async () => {
        const fixture = await render(6);
        const el = fixture.nativeElement as HTMLElement;

        expect(networking.getPublicOrganizations).toHaveBeenCalledWith(undefined, 6);
        expect(el.querySelectorAll('.public-org-card').length).toBe(2);
        expect(el.querySelector('.public-org-meta')?.textContent).toContain('Health · Dhaka');
        const link = el.querySelector('.public-org-count') as HTMLAnchorElement;
        expect(link.getAttribute('href')).toBe('/portal/directory?view=orgs&org=City%20Hospital');
        expect(link.textContent).toContain('3');
        expect(el.textContent).toContain('Sign in to see who works where');
    });

    it('drops the sign-in hint for a signed-in member', async () => {
        signedIn.set(true);
        const fixture = await render();
        expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Sign in to see');
    });

    it('stays hidden and never calls the API while the setting is off', async () => {
        enabled.set(false);
        const fixture = await render();
        expect(networking.getPublicOrganizations).not.toHaveBeenCalled();
        expect((fixture.nativeElement as HTMLElement).querySelector('.public-orgs')).toBeNull();
    });

    it('loads once the setting turns on after first render', async () => {
        enabled.set(false);
        const fixture = await render();
        enabled.set(true);
        fixture.detectChanges();
        expect(networking.getPublicOrganizations).toHaveBeenCalledTimes(1);
        expect((fixture.nativeElement as HTMLElement).querySelector('.public-orgs')).not.toBeNull();
    });

    it('hides itself when the API fails', async () => {
        networking.getPublicOrganizations.mockReturnValue(throwError(() => new Error('404')));
        const fixture = await render();
        expect((fixture.nativeElement as HTMLElement).querySelector('.public-orgs')).toBeNull();
    });
});
