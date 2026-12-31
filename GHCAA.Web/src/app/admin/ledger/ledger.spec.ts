import { ComponentFixture, TestBed } from '@angular/core/testing';
import { createNotificationServiceMock } from '../../core/testing/testing-utils';
import { Ledger } from './ledger';
import { LedgerService } from '../../core/services/ledger.service';
import { NotificationService } from '../../core/services/notification.service';
import { of, throwError } from 'rxjs';

describe('Ledger Component', () => {
    let component: Ledger;
    let fixture: ComponentFixture<Ledger>;
    let ledgerServiceMock: any;
    let notificationServiceMock: any;

    beforeEach(async () => {
        ledgerServiceMock = {
            getSummary: vi.fn().mockReturnValue(of({ totalIncome: 0, totalExpense: 0, netBalance: 0 })),
            getRecords: vi.fn().mockReturnValue(of({ items: [], totalItems: 0, totalPages: 0 })),
            addRecord: vi.fn().mockReturnValue(of({ success: true })),
            reverseRecord: vi.fn().mockReturnValue(of({ id: 9 }))
        };

        notificationServiceMock = createNotificationServiceMock();

        await TestBed.configureTestingModule({
            imports: [Ledger],
            providers: [
                { provide: LedgerService, useValue: ledgerServiceMock },
                { provide: NotificationService, useValue: notificationServiceMock }
            ]
        }).compileComponents();

        fixture = TestBed.createComponent(Ledger);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should load summary and records on init', () => {
        expect(ledgerServiceMock.getSummary).toHaveBeenCalled();
        expect(ledgerServiceMock.getRecords).toHaveBeenCalled();
    });

    it('offers only income categories for an income record', () => {
        component.newRecord.recordType = 'Income';
        const values = component.categoryOptions().map(o => o.value);
        expect(values).toContain('MembershipFee');
        expect(values).not.toContain('Salary');
    });

    it('offers only expense categories for an expense record', () => {
        component.newRecord.recordType = 'Expense';
        const values = component.categoryOptions().map(o => o.value);
        expect(values).toContain('Salary');
        expect(values).not.toContain('MembershipFee');
    });

    it('resets the category when the type changes and the old one no longer applies', () => {
        component.newRecord.financialCategory = 'MembershipFee';
        component.newRecord.recordType = 'Expense';
        component.onTypeChange();
        expect(component.newRecord.financialCategory).toBe('Event');
    });

    it('keeps the category when it is valid for the new type', () => {
        component.newRecord.financialCategory = 'Other';
        component.newRecord.recordType = 'Expense';
        component.onTypeChange();
        expect(component.newRecord.financialCategory).toBe('Other');
    });

    describe('reversing an entry', () => {
        const entry = { id: 4, recordType: 'Expense', financialCategory: 'Event', amount: 200, description: 'Hall rent' } as any;
        const show = (...rows: any[]) => { component.transactions.set(rows); fixture.detectChanges(); };
        const button = (id: string) => fixture.nativeElement.querySelector(`[data-testid="${id}"]`) as HTMLButtonElement | null;

        it('offers Reverse only on an entry that is neither a reversal nor already reversed', () => {
            show(entry, { ...entry, id: 5 }, { ...entry, id: 6, amount: -200, reversesRecordId: 5 });

            expect(button('reverse-4')).not.toBeNull();
            expect(button('reverse-5')).toBeNull();
            expect(button('reverse-6')).toBeNull();
        });

        it('offers no Reverse on a payment entry, and says why', () => {
            const payment = { ...entry, id: 7, recordType: 'Income', paymentHistoryId: 31 };
            show(payment);

            expect(button('reverse-7')).toBeNull();
            expect(component.irreversibleLabel(payment)).toBe('Payment');

            show(payment, { ...payment, id: 8, paymentHistoryId: null, amount: -200, reversesRecordId: 7 });
            expect(component.irreversibleLabel(component.transactions()[0])).toBe('Reversed');
            expect(component.irreversibleLabel(component.transactions()[1])).toBe('Reversal');
        });

        it('shows a reversed expense as money back', () => {
            expect(component.signedAmount(entry)).toBe(-200);
            expect(component.signedAmount({ ...entry, amount: -200 })).toBe(200);
        });

        it('needs a reason, then sends it trimmed and reloads', () => {
            show(entry);
            button('reverse-4')!.click();
            component.reverseReason.set(' a ');
            fixture.detectChanges();
            expect(button('confirm-reverse')!.disabled).toBe(true);

            component.reverseReason.set(' Entered twice ');
            fixture.detectChanges();
            ledgerServiceMock.getRecords.mockClear();
            button('confirm-reverse')!.click();

            expect(ledgerServiceMock.reverseRecord).toHaveBeenCalledWith(4, 'Entered twice');
            expect(component.reversing()).toBeNull();
            expect(ledgerServiceMock.getRecords).toHaveBeenCalled();
        });

        it('keeps the dialog open with the server message when refused', () => {
            ledgerServiceMock.reverseRecord.mockReturnValue(throwError(() => ({ error: { detail: 'This entry is already reversed.' } })));
            component.openReverse(entry);
            component.reverseReason.set('Entered twice');

            component.reverse();

            expect(component.reversing()).toBe(entry);
            expect(component.reverseError()).toBe('This entry is already reversed.');
            expect(component.submitting()).toBe(false);
        });
    });
});
