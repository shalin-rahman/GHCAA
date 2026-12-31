// @vitest-environment jsdom
import { TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { PaperCountCard } from './paper-count';
import { ElectionsService } from '../../../core/services/elections.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { OrgConfigService } from '../../../core/services/org-config.service';

describe('PaperCountCard', () => {
    let elections: any;
    let confirm: any;
    const saved = { issued: 100, unused: 30, spoiled: 2, enteredByUserId: 5, enteredAt: '2026-10-01T10:00:00Z', approvedAt: null };

    function create(myPermissions: string[], record: any = saved, phase = 'Counting') {
        elections = {
            getPaperCount: vi.fn().mockReturnValue(record ? of(record) : throwError(() => ({ status: 404 }))),
            enterPaperCount: vi.fn().mockReturnValue(of(undefined)),
            approvePaperCount: vi.fn().mockReturnValue(of(undefined))
        };
        confirm = { confirm: vi.fn().mockReturnValue(of(true)) };
        TestBed.configureTestingModule({
            imports: [PaperCountCard],
            providers: [
                { provide: ElectionsService, useValue: elections },
                { provide: NotificationService, useValue: { success: vi.fn() } },
                { provide: ConfirmDialogService, useValue: confirm },
                { provide: OrgConfigService, useValue: { config: () => null, dateFormat: () => 'dd-MM-yyyy' } }
            ]
        });
        const fixture = TestBed.createComponent(PaperCountCard);
        fixture.componentRef.setInput('election', { id: 1, phase, myPermissions });
        fixture.detectChanges();
        return fixture;
    }
    const find = (fixture: ReturnType<typeof create>, selector: string) => fixture.nativeElement.querySelector(selector);

    it('paper count refuses parts above issued', () => {
        const component = create(['Count', 'ViewDashboard'], null).componentInstance;
        component.form = { issued: 10, unused: 8, spoiled: 3 };

        component.save();

        expect(elections.enterPaperCount).not.toHaveBeenCalled();
        expect(component.formError()).toBeTruthy();
    });

    it('enters the three figures', () => {
        const component = create(['Count', 'ViewDashboard'], null).componentInstance;
        component.form = { issued: 10, unused: 8, spoiled: 2 };

        component.save();

        expect(elections.enterPaperCount).toHaveBeenCalledWith(1, { issued: 10, unused: 8, spoiled: 2 });
    });

    it('approve sends the figures on screen', async () => {
        const fixture = create(['Declare', 'ViewDashboard']);

        expect(find(fixture, '[data-action="approve-paper"]')).not.toBeNull();
        await fixture.componentInstance.approve();

        expect(elections.approvePaperCount).toHaveBeenCalledWith(1, { issued: 100, unused: 30, spoiled: 2 });
    });

    it('reloads the figures when the approval is refused (409)', async () => {
        const fixture = create(['Declare', 'ViewDashboard']);
        elections.approvePaperCount.mockReturnValue(throwError(() => ({ status: 409 })));

        await fixture.componentInstance.approve();

        expect(elections.getPaperCount).toHaveBeenCalledTimes(2);
    });

    it('approve hidden without the permission', () => {
        const fixture = create(['Count', 'ViewDashboard']);

        expect(find(fixture, '[data-action="approve-paper"]')).toBeNull();
    });

    it('entry form hidden without the permission', () => {
        const fixture = create(['ViewDashboard']);

        expect(find(fixture, '[data-action="save-paper"]')).toBeNull();
    });

    it('offers no change once approved', () => {
        const fixture = create(['Count', 'Declare', 'ViewDashboard'], { ...saved, approvedAt: '2026-10-02T10:00:00Z' });

        expect(find(fixture, '[data-action="save-paper"]')).toBeNull();
        expect(find(fixture, '[data-action="approve-paper"]')).toBeNull();
    });

    it('reads a time sent without Z as UTC', () => {
        const fixture = create(['ViewDashboard'], { ...saved, enteredAt: '2026-10-01T23:30:00' });
        const local = new Date('2026-10-01T23:30:00Z');

        expect(find(fixture, '[data-row="paper-saved"]').textContent)
            .toContain(`${local.getHours() % 12 || 12}:${String(local.getMinutes()).padStart(2, '0')}`);
    });

    it('does not call a failed load "nothing entered", and can retry', () => {
        const fixture = create(['Count', 'ViewDashboard'], null);
        expect(find(fixture, '[data-card="paper"]').textContent).toContain('Nothing entered yet');
        elections.getPaperCount.mockReturnValue(throwError(() => ({ status: 500 })));

        fixture.componentInstance.reload();
        fixture.detectChanges();

        expect(find(fixture, '[data-card="paper"]').textContent).not.toContain('Nothing entered yet');
        expect(find(fixture, '[data-action="save-paper"]')).toBeNull();
        elections.getPaperCount.mockReturnValue(of(saved));
        find(fixture, '[data-action="retry-paper"]').click();
        fixture.detectChanges();
        expect(find(fixture, '[data-row="paper-saved"]')).not.toBeNull();
    });

    it('ignores figures that arrive after another election was picked', () => {
        const fixture = create(['ViewDashboard'], null);
        const late = new Subject<typeof saved>();
        elections.getPaperCount.mockReturnValueOnce(late).mockReturnValueOnce(throwError(() => ({ status: 404 })));

        fixture.componentRef.setInput('election', { id: 2, phase: 'Counting', myPermissions: ['ViewDashboard'] });
        fixture.detectChanges();
        fixture.componentRef.setInput('election', { id: 3, phase: 'Counting', myPermissions: ['ViewDashboard'] });
        fixture.detectChanges();
        late.next(saved);

        expect(fixture.componentInstance.record()).toBeNull();
    });

    it('stays hidden before polling', () => {
        const fixture = create(['Count', 'ViewDashboard'], null, 'Campaign');

        expect(find(fixture, '[data-card="paper"]')).toBeNull();
        expect(elections.getPaperCount).not.toHaveBeenCalled();
    });
});
