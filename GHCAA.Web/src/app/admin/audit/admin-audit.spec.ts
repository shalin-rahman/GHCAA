import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AdminAudit } from './admin-audit';
import { AdminService } from '../../core/services/admin.service';

describe('AdminAudit', () => {
    let fixture: ComponentFixture<AdminAudit>;
    const logs = [
        {
            id: 1, memberId: 200, activityType: 'Payment Verified', description: 'Registration fee verified',
            timestamp: '2026-11-05T06:00:00', ipAddress: '10.0.0.9', source: 'Web', member: { fullName: 'Rina Akter' }
        },
        { id: 2, memberId: null, activityType: 'AllowedOriginsChanged', description: 'Origins edited', timestamp: '2026-11-06T06:00:00' }
    ];

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [AdminAudit],
            providers: [{ provide: AdminService, useValue: { getGlobalActivityLog: () => of(logs) } }]
        }).compileComponents();
        fixture = TestBed.createComponent(AdminAudit);
        fixture.detectChanges();
    });

    const rows = () => [...fixture.nativeElement.querySelectorAll('.audit-item')] as HTMLElement[];

    it('shows the type, description, date and member the API returns', () => {
        const row = rows()[0].textContent;
        expect(row).toContain('Payment Verified');
        expect(row).toContain('Registration fee verified');
        expect(row).toContain('05-11-2026');
        expect(row).toContain('Member: Rina Akter');
        expect(row).toContain('💰');
    });

    it('names no member on a row that has none', () => {
        expect(rows()[1].querySelector('.user')).toBeNull();
    });

    it.each(['verified', 'rina', '10.0.0.9'])('finds a row by "%s"', query => {
        fixture.componentInstance.searchQuery.set(query);
        fixture.detectChanges();
        expect(rows().length).toBe(1);
        expect(rows()[0].textContent).toContain('Payment Verified');
    });
});
