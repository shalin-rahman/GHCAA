// @vitest-environment jsdom
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AmendmentVote } from './amendment-vote';
import { ConstitutionService } from '../../../core/services/constitution.service';
import { OrgConfigService } from '../../../core/services/org-config.service';

describe('AmendmentVote', () => {
    let fixture: ComponentFixture<AmendmentVote>;
    let component: AmendmentVote;
    let service: { vote: ReturnType<typeof vi.fn> };

    beforeEach(async () => {
        service = { vote: vi.fn().mockReturnValue(of({ message: 'Vote recorded.' })) };
        await TestBed.configureTestingModule({
            imports: [AmendmentVote],
            providers: [
                { provide: ConstitutionService, useValue: service },
                { provide: OrgConfigService, useValue: { dateFormat: () => 'dd-MM-yyyy' } }
            ]
        }).compileComponents();
        fixture = TestBed.createComponent(AmendmentVote);
        component = fixture.componentInstance;
        component.amendment = {
            id: 7, version: '5.0', content: 'Article 9 as proposed.', changeSummary: 'Longer term.',
            votingOpensOn: '2026-12-01T06:00:00.000', votingClosesOn: '2026-12-20T06:00:00.000'
        };
        fixture.detectChanges();
    });

    it('FR-36: shows the proposed text and the closing date', () => {
        const text = fixture.nativeElement.textContent;

        expect(text).toContain('Article 9 as proposed.');
        expect(text).toContain('20-12-2026');
    });

    it('FR-36: sends the vote with trimmed remarks and reports the outcome', () => {
        component.voteComments.set('  Supported.  ');

        component.castVote(true);

        expect(service.vote).toHaveBeenCalledWith(7, true, 'Supported.');
        expect(component.voteOutcome()).toBe('recorded');
    });

    it('FR-36: ignores a second vote once one is recorded', () => {
        component.castVote(true);
        component.castVote(false);

        expect(service.vote).toHaveBeenCalledTimes(1);
    });

    it('FR-36: shows the reason the server gives for refusing a vote', () => {
        service.vote.mockReturnValue(throwError(() => ({ error: { detail: 'You have already voted on this amendment.' } })));

        component.castVote(false);
        fixture.detectChanges();

        expect(fixture.nativeElement.querySelector('.vote-result.error').textContent)
            .toContain('You have already voted on this amendment.');
    });
});
