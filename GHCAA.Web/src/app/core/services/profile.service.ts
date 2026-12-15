import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { API_ENDPOINTS } from '../constants/app.constants';
import { AuthService } from './auth.service';
import { silentHeaders } from '../utils/http.util';
import { 
    MembershipStatus, 
    MembershipType, 
    MemberCategory,
    Gender, 
    BloodGroup,
    AcademicRecord,
    ProfessionalRecord,
    MemberProfile,
    ECHistoryRecord
} from '../models/business.models';

export interface UnsubscribeResult {
    kind: string;
    subscribed: boolean;
}





@Injectable({
    providedIn: 'root'
})
export class ProfileService {
    private http = inject(HttpClient);
    private authService = inject(AuthService);
    private apiUrl = API_ENDPOINTS.PROFILE;

    getProfile(): Observable<MemberProfile> {
        const user = this.authService.currentUser();
        if (user && user.role === 'SuperAdmin') {
            return of({
                id: 0,
                fullName: 'System Administrator',
                email: 'superadmin@ghcaa.com',
                mobileNo: '00000000000',
                status: 'Active',
                membershipType: 'Executive',
                category: 'None',
                academicHistory: [],
                professionalHistory: [],
                presentAddress: 'Backend Server',
                permanentAddress: 'Backend Server',
                gender: 'Male',
                bloodGroup: 'APositive',
                isMobilePublic: false,
                isEmailPublic: false,
                isAddressPublic: false
            } as MemberProfile);

        }
        return this.http.get<MemberProfile>(this.apiUrl);
    }

    updateProfile(profile: any): Observable<any> {
        return this.http.put(this.apiUrl, profile);
    }

    getMyPendingSummary(): Observable<any> {
        return this.http.get<any>(API_ENDPOINTS.PENDING.MY_SUMMARY);
    }

    getIDCard(): Observable<{ dataUri: string }> {
        return this.http.get<{ dataUri: string }>(`${this.apiUrl}/id-card`);
    }

    uploadPhoto(file: File): Observable<any> {
        const formData = new FormData();
        formData.append('photo', file);
        return this.http.post<any>(`${this.apiUrl}/photo`, formData);
    }

    uploadSignature(file: File): Observable<any> {
        const formData = new FormData();
        formData.append('signature', file);
        return this.http.post<any>(`${this.apiUrl}/signature`, formData);
    }

    getCertificate(): Observable<{ dataUri: string }> {
        return this.http.get<{ dataUri: string }>(`${this.apiUrl}/certificate`);
    }

    changePassword(oldPassword: string, newPassword: string): Observable<any> {
        return this.http.post(`${this.apiUrl}/change-password`, { oldPassword, newPassword });
    }

    // The GET turns the mail kind off, so call it only when the page opens.
    unsubscribe(token: string): Observable<UnsubscribeResult> {
        return this.http.get<UnsubscribeResult>(API_ENDPOINTS.UNSUBSCRIBE.ROOT, { params: { token }, headers: silentHeaders() });
    }

    undoUnsubscribe(token: string): Observable<UnsubscribeResult> {
        return this.http.post<UnsubscribeResult>(API_ENDPOINTS.UNSUBSCRIBE.UNDO, { token }, { headers: silentHeaders() });
    }
}
