import { Component, ChangeDetectionStrategy, ElementRef, Injector, Input, OnInit, afterNextRender, computed, effect, inject, signal, untracked } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NetworkingService, PublicOrganization } from '../../core/services/networking.service';
import { OrgConfigService } from '../../core/services/org-config.service';
import { AuthService } from '../../core/services/auth.service';
import { ROUTES } from '../../core/constants/app.constants';

// Employers and member counts for anonymous visitors. The count links to the members-only
// list, so the auth guard sends a visitor to sign in first and back here afterwards.
@Component({
    selector: 'app-public-organizations',
    standalone: true,
    imports: [RouterLink],
    templateUrl: './public-organizations.html',
    styleUrl: './public-organizations.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class PublicOrganizationsComponent implements OnInit {
    @Input() limit?: number;
    @Input() showAllLink = false;

    private networking = inject(NetworkingService);
    private orgConfig = inject(OrgConfigService);
    private auth = inject(AuthService);
    private route = inject(ActivatedRoute, { optional: true });
    private host = inject(ElementRef<HTMLElement>);
    private injector = inject(Injector);

    readonly portalDirectory = ROUTES.PORTAL_DIRECTORY;
    enabled = computed(() => this.orgConfig.isFeatureEnabled('enablePublicOrganizations'));
    signedIn = computed(() => this.auth.isAuthenticated());
    organizations = signal<PublicOrganization[]>([]);
    private requested = false;
    private ready = signal(false);

    constructor() {
        // Config can arrive after first render, so wait for the flag rather than reading it once.
        // ready waits for ngOnInit so the limit input is already set.
        effect(() => {
            if (!this.ready() || !this.enabled() || this.requested) return;
            this.requested = true;
            untracked(() => this.load());
        });
    }

    ngOnInit() {
        this.ready.set(true);
    }

    meta(o: PublicOrganization): string {
        return [o.sector, o.location].filter(Boolean).join(' · ');
    }

    private load() {
        this.networking.getPublicOrganizations(undefined, this.limit).subscribe({
            next: list => {
                this.organizations.set(list ?? []);
                this.scrollToAnchor();
            },
            error: () => this.organizations.set([])
        });
    }

    // The landing page's "See all" link lands on #organisations before this list has loaded,
    // so the router's own anchor scroll finds nothing. Scroll once the section exists.
    private scrollToAnchor() {
        if (this.route?.snapshot?.fragment !== 'organisations') return;
        afterNextRender(() => {
            this.host.nativeElement.querySelector('#organisations')?.scrollIntoView?.({ behavior: 'smooth' });
        }, { injector: this.injector });
    }
}
