// @vitest-environment jsdom
import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { Unsubscribe } from './unsubscribe';
import { ProfileService } from '../../core/services/profile.service';

describe('Unsubscribe', () => {
    let profile: any;

    function create(query: Record<string, string>, call: any = of({ kind: 'committee-changes', subscribed: false })) {
        profile = {
            unsubscribe: vi.fn().mockReturnValue(call),
            undoUnsubscribe: vi.fn().mockReturnValue(of({ kind: 'committee-changes', subscribed: true }))
        };
        TestBed.configureTestingModule({
            imports: [Unsubscribe],
            providers: [
                provideRouter([]),
                { provide: ProfileService, useValue: profile },
                { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } }
            ]
        });
        const fixture = TestBed.createComponent(Unsubscribe);
        fixture.detectChanges();
        return { fixture, el: fixture.nativeElement as HTMLElement };
    }

    it('confirms unsubscribe', () => {
        const { el } = create({ token: 'abc' });

        expect(profile.unsubscribe).toHaveBeenCalledWith('abc');
        expect(el.textContent).toContain('You are unsubscribed');
        expect(el.textContent).toContain('"Committee changes"');
    });

    it('undo turns the kind back on', () => {
        const { fixture, el } = create({ token: 'abc' });

        (el.querySelector('button') as HTMLButtonElement).click();
        fixture.detectChanges();

        expect(profile.undoUnsubscribe).toHaveBeenCalledWith('abc');
        expect(el.textContent).toContain('Subscription restored');
        expect(el.querySelector('button')).toBeNull();
    });

    it('shows the server error for a bad token', () => {
        const bad = throwError(() => new HttpErrorResponse({
            status: 400, error: { code: 'UNSUBSCRIBE_TOKEN_INVALID', detail: 'This link is not valid.' }
        }));
        const { el } = create({ token: 'forged' }, bad);

        expect(el.querySelector('.error-msg')?.textContent).toContain('This link is not valid.');
        expect(el.textContent).not.toContain('You are unsubscribed');
    });

    it('does not call the server without a token', () => {
        const { el } = create({});

        expect(profile.unsubscribe).not.toHaveBeenCalled();
        expect(el.querySelector('.error-msg')?.textContent).toContain('This link is not valid.');
    });
});
