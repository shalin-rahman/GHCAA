import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { createNotificationServiceMock } from '../../../core/testing/testing-utils';
import { NotificationService } from '../../../core/services/notification.service';
import { AdminService } from '../../../core/services/admin.service';
import { MemberImportModalComponent, MemberImportResult } from './member-import-modal.component';

describe('MemberImportModalComponent', () => {
    let fixture: ComponentFixture<MemberImportModalComponent>;
    let component: MemberImportModalComponent;
    let admin: any;
    let notify: any;

    const response: MemberImportResult = {
        successCount: 2, failureCount: 1, errors: ['Row 4: Missing Full Name — skipped.'],
        tables: [
            { table: 'Members', inserted: 1, updated: 1, skipped: 1 },
            { table: 'PaymentHistories', inserted: 0, updated: 0, skipped: 2 },
        ]
    };

    beforeEach(async () => {
        admin = { importMembers: vi.fn().mockReturnValue(of(response)) };
        notify = createNotificationServiceMock();

        await TestBed.configureTestingModule({
            imports: [MemberImportModalComponent],
            providers: [
                { provide: AdminService, useValue: admin },
                { provide: NotificationService, useValue: notify }
            ]
        }).compileComponents();

        fixture = TestBed.createComponent(MemberImportModalComponent);
        component = fixture.componentInstance;
        component.importFile.set(new File(['x'], 'members.xlsx'));
        fixture.detectChanges();
    });

    function text(): string {
        return fixture.nativeElement.textContent;
    }

    it('stays open after an import and shows the counts for each table', () => {
        const closed = vi.fn();
        const imported = vi.fn();
        component.closed.subscribe(closed);
        component.imported.subscribe(imported);

        component.executeImport();
        fixture.detectChanges();

        expect(imported).toHaveBeenCalled();
        expect(closed).not.toHaveBeenCalled();
        const rows = Array.from(fixture.nativeElement.querySelectorAll('tbody tr')) as HTMLElement[];
        const cells = (r: HTMLElement) => Array.from(r.querySelectorAll('td')).map(c => c.textContent!.trim()).join(' ');
        expect(rows.map(cells)).toEqual(['Members 1 1 1', 'Payments 0 0 2']);
        expect(text()).toContain('Row 4: Missing Full Name');
    });

    it('closes when Done is pressed', () => {
        const closed = vi.fn();
        component.closed.subscribe(closed);
        component.executeImport();
        fixture.detectChanges();

        const done = Array.from(fixture.nativeElement.querySelectorAll('.modal-footer button') as NodeListOf<HTMLButtonElement>)
            .find(b => b.textContent!.trim() === 'Done')!;
        done.click();

        expect(closed).toHaveBeenCalled();
    });

    it('warns and shows the rollback message when nothing was saved', () => {
        admin.importMembers.mockReturnValue(of({
            successCount: 0, failureCount: 2,
            errors: ['Row 3: a record could not be written, so the import stopped. Nothing was saved.'],
            tables: [{ table: 'Members', inserted: 0, updated: 0, skipped: 0 }]
        }));

        component.executeImport();
        fixture.detectChanges();

        expect(notify.warning).toHaveBeenCalled();
        expect(text()).toContain('Nothing was saved');
    });

    it('lists the refused rows and keeps the form open', () => {
        admin.importMembers.mockReturnValue(throwError(() => ({
            status: 400,
            error: { errors: [{ rowIndex: 3, columnKey: 'Born', message: 'Not a date.' }] }
        })));

        component.executeImport();
        fixture.detectChanges();

        const cells = Array.from(fixture.nativeElement.querySelectorAll('tbody td') as NodeListOf<HTMLElement>)
            .map(c => c.textContent!.trim());
        expect(cells).toEqual(['4', 'Born', 'Not a date.']);
        expect(component.result()).toBeNull();
    });

    it('keeps the form open on a server error', () => {
        admin.importMembers.mockReturnValue(throwError(() => new Error('500')));

        component.executeImport();
        fixture.detectChanges();

        expect(notify.error).toHaveBeenCalled();
        expect(component.result()).toBeNull();
        expect(component.isImporting()).toBe(false);
    });
});
