import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_ENDPOINTS } from '../constants/app.constants';

/** Mirrors `GHCAA.Domain.Models.Constitution`. */
export interface Constitution {
    id: number;
    version: string;
    /** Full text of the governing document. */
    content: string;
    pdfUrl?: string | null;
    effectiveDate: string;
    supersededDate?: string | null;
    isActive: boolean;
    changeSummary: string;
}

/** A proposed amendment. Dates are UTC without a zone, so read them with `utcToLocal`. */
export interface AmendmentProposal {
    id: number;
    version: string;
    content: string;
    changeSummary: string;
    route?: string | null;
    circulatedOn?: string | null;
    votingOpensOn?: string | null;
    votingClosesOn?: string | null;
}

/**
 * Public reader for the versioned constitution repository.
 *
 * `GET constitution` and `GET constitution/history` are `[AllowAnonymous]`, so this works
 * on the public site with no session. `getAmendments` and `vote` need a member login.
 */
@Injectable({ providedIn: 'root' })
export class ConstitutionService {
    private http = inject(HttpClient);

    /**
     * The active version. The API answers 404 when no active row exists, which is a normal
     * state rather than an error — callers fall back to the static PDF — so error toasts
     * are suppressed here.
     */
    getCurrent(): Observable<Constitution> {
        const headers = new HttpHeaders().set('X-Skip-Error-Notify', 'true');
        return this.http.get<Constitution>(API_ENDPOINTS.GOVERNANCE.CONSTITUTION, { headers });
    }

    getHistory(): Observable<Constitution[]> {
        const headers = new HttpHeaders().set('X-Skip-Error-Notify', 'true');
        return this.http.get<Constitution[]>(API_ENDPOINTS.GOVERNANCE.CONSTITUTION_HISTORY, { headers });
    }

    getAmendments(): Observable<AmendmentProposal[]> {
        const headers = new HttpHeaders().set('X-Skip-Error-Notify', 'true');
        return this.http.get<AmendmentProposal[]>(API_ENDPOINTS.GOVERNANCE.AMENDMENTS, { headers });
    }

    /** One vote per member is enforced server-side by a unique (ConstitutionId, MemberId) index. */
    vote(id: number, isFor: boolean, comments?: string): Observable<{ message: string }> {
        // The card shows the server's reason, so the global toast stays quiet.
        const headers = new HttpHeaders().set('X-Skip-Error-Notify', 'true');
        const query = comments ? `?comments=${encodeURIComponent(comments)}` : '';
        return this.http.post<{ message: string }>(
            `${API_ENDPOINTS.GOVERNANCE.CONSTITUTION_VOTE(id)}${query}`,
            isFor,
            { headers }
        );
    }
}
