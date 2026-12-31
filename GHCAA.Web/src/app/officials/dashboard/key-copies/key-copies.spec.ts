// @vitest-environment jsdom
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { KeyCopiesCard } from './key-copies';
import { ElectionsService } from '../../../core/services/elections.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { OrgConfigService } from '../../../core/services/org-config.service';
import { ElectionKeyCopyDto } from '../../../core/models/election.models';

describe('KeyCopiesCard', () => {
    let elections: any;
    let confirm: any;
    const copy = (over: Partial<ElectionKeyCopyDto>): ElectionKeyCopyDto =>
        ({ appointmentId: 1, holderName: 'Rina', recordedAt: '2026-10-01T10:00:00Z', confirmedAt: null, isMine: false, ...over });

    function create(copies: ElectionKeyCopyDto[]) {
        elections = { confirmKeyCopy: vi.fn().mockReturnValue(of(undefined)) };
        confirm = { confirm: vi.fn().mockReturnValue(of(true)) };
        TestBed.configureTestingModule({
            imports: [KeyCopiesCard],
            providers: [
                { provide: ElectionsService, useValue: elections },
                { provide: NotificationService, useValue: { success: vi.fn() } },
                { provide: ConfirmDialogService, useValue: confirm },
                { provide: OrgConfigService, useValue: { config: () => null, dateFormat: () => 'dd-MM-yyyy' } }
            ]
        });
        const fixture = TestBed.createComponent(KeyCopiesCard);
        fixture.componentRef.setInput('electionId', 1);
        fixture.componentRef.setInput('copies', copies);
        fixture.detectChanges();
        return fixture;
    }
    const button = (fixture: ReturnType<typeof create>) => fixture.nativeElement.querySelector('[data-action="confirm-copy"]');

    it('only a holder sees confirm', () => {
        expect(button(create([copy({ isMine: false })]))).toBeNull();
        TestBed.resetTestingModule();
        expect(button(create([copy({ isMine: true })]))).not.toBeNull();
        TestBed.resetTestingModule();
        expect(button(create([copy({ isMine: true, confirmedAt: '2026-10-02T10:00:00Z' })]))).toBeNull();
    });

    it('reads a time sent without Z as UTC', () => {
        const fixture = create([copy({ recordedAt: '2026-10-01T23:30:00' })]);
        const local = new Date('2026-10-01T23:30:00Z');
        const two = (n: number) => String(n).padStart(2, '0');

        expect(fixture.nativeElement.textContent).toContain(`${two(local.getDate())}-${two(local.getMonth() + 1)}-${local.getFullYear()}`);
        expect(fixture.nativeElement.textContent).toContain(`${local.getHours() % 12 || 12}:${two(local.getMinutes())}`);
    });

    it('confirms after the dialog and asks for a reload', async () => {
        const fixture = create([copy({ isMine: true })]);
        const changed = vi.fn();
        fixture.componentInstance.changed.subscribe(changed);

        await fixture.componentInstance.confirm();

        expect(elections.confirmKeyCopy).toHaveBeenCalledWith(1);
        expect(changed).toHaveBeenCalled();
    });

    it('sends nothing when the holder cancels', async () => {
        const fixture = create([copy({ isMine: true })]);
        confirm.confirm.mockReturnValue(of(false));

        await fixture.componentInstance.confirm();

        expect(elections.confirmKeyCopy).not.toHaveBeenCalled();
    });

    it('reloads on a 409', async () => {
        const fixture = create([copy({ isMine: true })]);
        elections.confirmKeyCopy.mockReturnValue(throwError(() => ({ status: 409 })));
        const changed = vi.fn();
        fixture.componentInstance.changed.subscribe(changed);

        await fixture.componentInstance.confirm();

        expect(changed).toHaveBeenCalled();
    });
});
