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

    const columns = [{ key: 'Name', header: 'Name' }, { key: 'Born', header: 'Born' }];
    const preview = (errors: object[] = []) => ({
        columns,
        rows: [{ rowIndex: 1, cells: ['Asha', 'soon'] }, { rowIndex: 3, cells: ['Say "hi", B', ''] }],
        errors,
        canCommit: errors.length === 0
    });
    const badDate = { rowIndex: 1, columnKey: 'Born', message: 'Not a date.' };

    const importButton = () => Array.from(fixture.nativeElement.querySelectorAll('.modal-footer button') as NodeListOf<HTMLButtonElement>)
        .find(b => b.textContent!.trim() === 'Import')!;

    function editCell(value: string) {
        const input = fixture.nativeElement.querySelector('td.cell-error input') as HTMLInputElement;
        input.value = value;
        input.dispatchEvent(new Event('change'));
        fixture.detectChanges();
    }

    beforeEach(async () => {
        admin = {
            importMembers: vi.fn().mockReturnValue(of(response)),
            previewImport: vi.fn().mockReturnValue(of(preview()))
        };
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

    it('commit disabled while errors remain', () => {
        admin.previewImport.mockReturnValue(of(preview([badDate])));
        component.runPreview();
        fixture.detectChanges();

        expect(importButton().disabled).toBe(true);
        expect(fixture.nativeElement.querySelector('td.cell-error')).not.toBeNull();
    });

    it('commit enabled after the last error is fixed', () => {
        admin.previewImport.mockReturnValue(of(preview([badDate])));
        component.runPreview();
        fixture.detectChanges();

        admin.previewImport.mockReturnValue(of(preview()));
        editCell('1990-01-01');

        expect(admin.previewImport).toHaveBeenCalledTimes(2);
        expect(importButton().disabled).toBe(false);
    });

    it('commits the edited rows as a csv file that keeps the sheet row numbers', async () => {
        admin.previewImport.mockReturnValue(of(preview([badDate])));
        component.runPreview();
        fixture.detectChanges();
        const fixed = preview();
        fixed.rows[0].cells[1] = '1990-01-01';
        admin.previewImport.mockReturnValue(of(fixed));
        editCell('1990-01-01');

        component.executeImport();

        const file = (admin.importMembers.mock.calls[0][0] as FormData).get('ExcelFile') as File;
        expect(file.name).toBe('members.csv');
        const content = await new Promise<string>(resolve => {
            const reader = new FileReader();
            reader.onload = () => resolve(reader.result as string);
            reader.readAsText(file);
        });
        expect(content).toBe('"Name","Born"\r\n"Asha","1990-01-01"\r\n\r\n"Say ""hi"", B",""\r\n');
    });

    it('lists errors that have no cell and keeps commit disabled', () => {
        admin.previewImport.mockReturnValue(of(preview([{ rowIndex: 0, columnKey: '', message: 'The file is empty.' }])));
        component.runPreview();
        fixture.detectChanges();

        expect(text()).toContain('Whole file: The file is empty.');
        expect(importButton().disabled).toBe(true);
    });

    it('marks the rows the import route refuses', () => {
        component.runPreview();
        admin.importMembers.mockReturnValue(throwError(() => ({ status: 400, error: { errors: [badDate] } })));

        component.executeImport();
        fixture.detectChanges();

        expect(fixture.nativeElement.querySelector('td.cell-error')).not.toBeNull();
        expect(component.result()).toBeNull();
    });

    it('lists every mappable field and sends the column the admin picks', async () => {
        component.excelHeaders.set(['Roll']);
        fixture.detectChanges();
        await fixture.whenStable();

        const labels = Array.from(fixture.nativeElement.querySelectorAll('.sys-prop') as NodeListOf<HTMLElement>)
            .map(e => e.textContent!.trim());
        expect(labels).toContain('Full Name');
        expect(labels).toContain('Payment Amount');

        const select = fixture.nativeElement.querySelector('.mapping-row select') as HTMLSelectElement;
        select.selectedIndex = Array.from(select.options).findIndex(o => o.textContent!.trim() === 'Roll');
        select.dispatchEvent(new Event('change'));

        const sent = admin.previewImport.mock.calls.at(-1)[0] as FormData;
        expect(JSON.parse(sent.get('ColumnMappingJson') as string)).toEqual({ Roll: 'FullName' });
    });

    it('auto-maps certificate headers to their own fields', () => {
        const own = ['HighestCertificate', 'HighestCertificateGroup', 'HighestCertificateSubject', 'HighestCertificatePassingYear',
            'GHCLastCertificate', 'GHCLastCertificateGroup', 'GHCLastCertificateSubject', 'GHCLastCertificatePassingYear'];
        const spaced = ['Highest Degree', 'Highest Degree Group', 'Highest Degree Subject', 'Highest Degree Passing Year'];
        const map = (headers: string[]) => {
            component.columnMapping = {};
            component['_autoMap'](headers);
            return component.columnMapping;
        };

        expect(map(own)).toEqual(Object.fromEntries(own.map(f => [f, f])));
        expect(map(spaced)).toEqual(Object.fromEntries(own.slice(0, 4).map((f, i) => [f, spaced[i]])));
        expect(map(['Highest Certificate Passing Year', 'Batch'])).toEqual(
            { HighestCertificatePassingYear: 'Highest Certificate Passing Year', GHCLastCertificatePassingYear: 'Batch' });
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
