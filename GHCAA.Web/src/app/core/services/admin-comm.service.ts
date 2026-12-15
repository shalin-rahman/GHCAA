import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_ENDPOINTS } from '../constants/app.constants';
import { buildHttpParams } from '../utils/http.util';

export const MessageChannels = { Email: 'Email', Sms: 'Sms' } as const;
export type MessageChannel = typeof MessageChannels[keyof typeof MessageChannels];

export interface EmailTemplate {
    id: number;
    channel: MessageChannel;
    code: string;
    subject: string;
    body: string;
    description: string;
    variables?: string;
}

/** Canonical member + org-level variables the backend substitutes into template bodies (CommunicationService.BuildTemplateVariables). */
export const TEMPLATE_VARIABLES = {
    Member: [
        'FullName', 'FatherName', 'MotherName', 'DateOfBirth', 'Gender', 'BloodGroup', 'NID',
        'MembershipNumber', 'MembershipType', 'Email', 'MobileNo', 'PresentAddress', 'PermanentAddress',
        'Status', 'Category', 'AppliedDate', 'ApprovedDate',
        'PassingYear', 'HSCAdmissionYear', 'SubjectGroup', 'ProfessionalSector', 'Designation'
    ],
    Organization: ['OrgName', 'OrgShortName', 'SupportEmail', 'PortalUrl', 'CurrentYear']
};

export interface EmailLog {
    id: number;
    recipientEmail: string;
    subject: string;
    body: string;
    sentDate: string;
    status: string;
    templateCode?: string;
    targetAudience?: string;
    errorMessage?: string;
    channel?: string;
    deliveryScope?: string;
}

export interface BatchPreview {
    recipients: number;
    optedOut: number;
}

export interface BatchQueued {
    batchId: number;
    recipients: number;
    skipped: number;
    message: string;
}

/** Pending counts rows not yet sent. Skipped counts members who opted out or were archived. */
export interface BatchStatus {
    id: number;
    status: string;
    recipients: number;
    pending: number;
    sent: number;
    failed: number;
    skipped: number;
    createdAt: string;
    completedAt?: string | null;
}

export interface CommunicationLogPage {
    items: EmailLog[];
    page: number;
    pageSize: number;
    totalCount: number;
}

@Injectable({
    providedIn: 'root'
})
export class AdminCommService {
    private http = inject(HttpClient);
    private apiUrl = API_ENDPOINTS.ADMIN.COMMUNICATION;

    getLogs(count: number = 100): Observable<EmailLog[]> {
        const params = buildHttpParams({ count });
        return this.http.get<EmailLog[]>(`${this.apiUrl}/logs`, { params });
    }

    getMemberLogs(memberId: number, page = 1, pageSize = 25): Observable<CommunicationLogPage> {
        const params = buildHttpParams({ page, pageSize });
        return this.http.get<CommunicationLogPage>(`${this.apiUrl}/member/${memberId}`, { params });
    }

    getTemplates(): Observable<EmailTemplate[]> {
        return this.http.get<EmailTemplate[]>(`${this.apiUrl}/templates`);
    }

    previewBatch(dto: any): Observable<BatchPreview> {
        return this.http.post<BatchPreview>(`${this.apiUrl}/send-batch/preview`, dto);
    }

    // The API answers 202: the batch is queued and a background worker sends it.
    sendBatch(dto: any): Observable<BatchQueued> {
        return this.http.post<BatchQueued>(`${this.apiUrl}/send-batch`, dto);
    }

    getBatch(id: number): Observable<BatchStatus> {
        return this.http.get<BatchStatus>(`${this.apiUrl}/batches/${id}`);
    }

    sendType(dto: any): Observable<any> {
        return this.http.post(`${this.apiUrl}/send-type`, dto);
    }

    sendCustom(dto: any): Observable<any> {
        return this.http.post(`${this.apiUrl}/send-custom`, dto);
    }

    saveTemplate(template: EmailTemplate): Observable<any> {
        if (template.id === 0) {
            return this.http.post(`${this.apiUrl}/templates`, template);
        }
        return this.http.put(`${this.apiUrl}/templates/${template.id}`, template);
    }

    deleteTemplate(id: number): Observable<any> {
        return this.http.delete(`${this.apiUrl}/templates/${id}`);
    }
}
