import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { NetworkingService } from '../../../../core/services/networking.service';
import { LandingEcPreview } from './ec-preview';

describe('LandingEcPreview', () => {
    const networking = { getCommittee: vi.fn(), getPeriods: vi.fn() };

    beforeEach(() => {
        networking.getPeriods.mockReturnValue(of([]));
        TestBed.configureTestingModule({
            imports: [LandingEcPreview],
            providers: [{ provide: NetworkingService, useValue: networking }],
        });
    });

    function render() {
        const fixture = TestBed.createComponent(LandingEcPreview);
        fixture.detectChanges();
        return fixture;
    }

    it('FR-46: the home page names the current office holders', () => {
        networking.getCommittee.mockReturnValue(of([
            { id: 1, fullName: 'Office Holder', ecHistory: [{ positionName: 'President', isCurrent: true }] },
            { id: 2, fullName: 'Ordinary Member', ecHistory: [] },
        ]));
        const text = render().nativeElement.textContent;
        expect(text).toContain('Office Holder');
        expect(text).not.toContain('Ordinary Member');
    });

    it('hides the section when the committee cannot be read', () => {
        networking.getCommittee.mockReturnValue(throwError(() => new Error('offline')));
        expect(render().componentInstance.isVisible()).toBe(false);
    });
});
