// @vitest-environment jsdom
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { PollingExtensionCard } from './polling-extension';
import { ElectionsService } from '../../../core/services/elections.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { OrgConfigService } from '../../../core/services/org-config.service';
import { AdminElectionDto } from '../../../core/models/election.models';

describe('PollingExtensionCard', () => {
    let elections: any;

    function create(over: Partial<AdminElectionDto> = {}) {
        elections = { requestPollingExtension: vi.fn().mockReturnValue(of({ id: 9, action: 'ExtendPolling' })) };
        TestBed.configureTestingModule({
            imports: [PollingExtensionCard],
            providers: [
                { provide: ElectionsService, useValue: elections },
                { provide: ConfirmDialogService, useValue: { confirm: vi.fn().mockReturnValue(of(true)) } },
                { provide: OrgConfigService, useValue: { config: () => ({ elections: { maxPollingExtensions: 2, maxExtensionHours: 24 } }) } }
            ]
        });
        const fixture = TestBed.createComponent(PollingExtensionCard);
        fixture.componentRef.setInput('election', { id: 1, phase: 'Polling', myPermissions: ['ChangePhase'], pollingExtensionCount: 1, ...over });
        fixture.detectChanges();
        return fixture;
    }
    const card = (fixture: ReturnType<typeof create>) => fixture.nativeElement.querySelector('[data-card="extension"]');

    it('extension form hidden outside polling', () => {
        expect(card(create({ phase: 'Campaign' }))).toBeNull();
    });

    it('extension form hidden without the permission', () => {
        expect(card(create({ myPermissions: ['ViewDashboard'] }))).toBeNull();
    });

    it('shows how many extensions are used and left', () => {
        expect(card(create()).textContent).toContain('1 used, 1 left');
    });

    it('offers no form once none is left', () => {
        const fixture = create({ pollingExtensionCount: 2 });

        expect(fixture.nativeElement.querySelector('[data-action="extend"]')).toBeNull();
    });

    it('extension request sends hours and reason', async () => {
        const fixture = create();
        const component = fixture.componentInstance;
        component.hours = 3;
        component.reason = '  Power cut at the venue  ';

        await component.request();
        fixture.detectChanges();

        expect(elections.requestPollingExtension).toHaveBeenCalledWith(1, 3, 'Power cut at the venue');
        expect(card(fixture).textContent).toContain('second person');
    });

    it('can ask again while one is waiting, in case it is rejected', async () => {
        const fixture = create();
        const component = fixture.componentInstance;
        component.hours = 3;
        component.reason = 'Power cut';

        await component.request();
        fixture.detectChanges();

        expect(fixture.nativeElement.querySelector('[data-action="extend"]')).not.toBeNull();
    });

    it('drops typed values when another election is picked', () => {
        const fixture = create();
        const component = fixture.componentInstance;
        component.hours = 3;
        component.reason = 'Power cut';

        fixture.componentRef.setInput('election', { id: 2, phase: 'Polling', myPermissions: ['ChangePhase'], pollingExtensionCount: 0 });
        fixture.detectChanges();

        expect(component.hours).toBeNull();
        expect(component.reason).toBe('');
    });

    it('refuses hours above the limit or a blank reason', async () => {
        const component = create({ maxExtensionHours: 6 }).componentInstance;
        component.hours = 7;
        component.reason = 'Power cut';
        await component.request();
        component.hours = 3;
        component.reason = ' ';
        await component.request();

        expect(elections.requestPollingExtension).not.toHaveBeenCalled();
    });
});
