// @vitest-environment jsdom
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Governance } from './governance';
import { NetworkingService } from '../../core/services/networking.service';
import { ConstitutionService } from '../../core/services/constitution.service';
import { EcPositionService } from '../../core/services/ec-position.service';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

describe('Governance Component', () => {
    let component: Governance;
    let fixture: ComponentFixture<Governance>;
    let networkServiceMock: any;
    let constitutionServiceMock: any;
    let positionServiceMock: any;

    beforeEach(async () => {
        networkServiceMock = {
            getPeriods: vi.fn().mockReturnValue(of([])),
            getCommittee: vi.fn().mockReturnValue(of([]))
        };

        constitutionServiceMock = {
            getAmendments: vi.fn().mockReturnValue(of([])),
            vote: vi.fn().mockReturnValue(of({ message: 'Vote recorded.' }))
        };

        positionServiceMock = {
            getActive: vi.fn().mockReturnValue(of([
                { id: 1, key: 'President', name: 'President', showOnBoard: true, seatCount: 1 },
                { id: 11, key: 'Member1', name: 'Member', showOnBoard: false, seatCount: 1 },
                { id: 16, key: 'Patron', name: 'Patron', showOnBoard: true, seatCount: 2 }
            ]))
        };

        await TestBed.configureTestingModule({
            imports: [Governance],
            providers: [
                provideRouter([]),
                { provide: NetworkingService, useValue: networkServiceMock },
                { provide: ConstitutionService, useValue: constitutionServiceMock },
                { provide: EcPositionService, useValue: positionServiceMock }
            ]
        }).compileComponents();

        fixture = TestBed.createComponent(Governance);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should load periods on init', () => {
        expect(networkServiceMock.getPeriods).toHaveBeenCalled();
    });

    it('FR-36: shows only the amendments whose voting is open', () => {
        const at = (days: number) => new Date(Date.now() + days * 86_400_000).toISOString().replace('Z', '');
        const proposal = (id: number, opens?: string, closes?: string) =>
            ({ id, version: `${id}.0`, content: 'Text', changeSummary: '', votingOpensOn: opens, votingClosesOn: closes });
        constitutionServiceMock.getAmendments.mockReturnValue(of([
            proposal(1, at(-3), at(-1)), proposal(2, at(-1), at(1)), proposal(3, at(1), at(3)), proposal(4)
        ]));

        component.ngOnInit();
        fixture.detectChanges();

        expect(component.openAmendments().map(a => a.id)).toEqual([2]);
        expect(fixture.nativeElement.querySelectorAll('app-amendment-vote').length).toBe(1);
    });

    it('FR-36: a failed amendment load leaves the committee page working', () => {
        constitutionServiceMock.getAmendments.mockReturnValue(throwError(() => new Error('down')));

        component.ngOnInit();

        expect(component.openAmendments()).toEqual([]);
        expect(component.loading()).toBe(false);
    });

    it('should identify board members correctly', () => {
        const president = { ecHistory: [{ position: 'President', isCurrent: true }] };
        const member = { ecHistory: [{ position: 'Member1', isCurrent: true }] };
        expect(component.isBoardMember(president)).toBe(true);
        expect(component.isBoardMember(member)).toBe(false);
    });

    it('FR-34: the board follows the ShowOnBoard flag, including positions an admin added', () => {
        const patron = { ecHistory: [{ position: 'Patron', positionId: 16, positionName: 'Patron', isCurrent: true }] };

        expect(component.isBoardMember(patron)).toBe(true);
        expect(component.getPositionName(patron)).toBe('Patron');
    });

    it('FR-34: board members are listed before the rest of the committee', () => {
        networkServiceMock.getCommittee.mockReturnValue(of([
            { id: 2, ecHistory: [{ position: 'Member1', positionId: 11, isCurrent: true }] },
            { id: 1, ecHistory: [{ position: 'President', positionId: 1, isCurrent: true }] },
            { id: 3, ecHistory: [] }
        ]));

        component.loadCommittee();

        expect(component.committee().map(m => m.id)).toEqual([1, 2]);
    });
});
