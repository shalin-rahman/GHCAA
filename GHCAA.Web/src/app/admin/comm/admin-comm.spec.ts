import { ComponentFixture, TestBed } from '@angular/core/testing';
import { createNotificationServiceMock } from '../../core/testing/testing-utils';
import { AdminComm } from './admin-comm';
import { AdminCommService, MessageChannels } from '../../core/services/admin-comm.service';
import { NotificationService } from '../../core/services/notification.service';
import { ActivatedRoute } from '@angular/router';
import { LookupService } from '../../core/services/lookup.service';
import { of, throwError } from 'rxjs';

describe('AdminComm Component', () => {
    let component: AdminComm;
    let fixture: ComponentFixture<AdminComm>;
    let commServiceMock: any;
    let notificationServiceMock: any;

    beforeEach(async () => {
        commServiceMock = {
            getTemplates: vi.fn().mockReturnValue(of([])),
            getLogs: vi.fn().mockReturnValue(of([])),
            saveTemplate: vi.fn().mockReturnValue(of({})),
            deleteTemplate: vi.fn().mockReturnValue(of({})),
            previewBatch: vi.fn().mockReturnValue(of({ recipients: 3, optedOut: 1 })),
            sendBatch: vi.fn().mockReturnValue(of({ batchId: 9, recipients: 3, skipped: 1, message: 'Emails queued' })),
            getBatch: vi.fn().mockReturnValue(of({ id: 9, status: 'Completed', recipients: 3, pending: 0, sent: 2, failed: 1, skipped: 1, createdAt: '2026-12-15T00:00:00Z' })),
            sendType: vi.fn().mockReturnValue(of({})),
            sendCustom: vi.fn().mockReturnValue(of({}))
        };

        notificationServiceMock = createNotificationServiceMock();

        await TestBed.configureTestingModule({
            imports: [AdminComm],
            providers: [
                { provide: AdminCommService, useValue: commServiceMock },
                { provide: NotificationService, useValue: notificationServiceMock },
                { provide: ActivatedRoute, useValue: { queryParams: of({}) } },
                { provide: LookupService, useValue: { getOptions: vi.fn().mockReturnValue(of([])), getAcademicYears: vi.fn().mockReturnValue(of([])) } }
            ]
        }).compileComponents();

        fixture = TestBed.createComponent(AdminComm);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    // 100.4
    it('shows counts before sending', () => {
        component.sendOptions.templateCode = 'T1';
        component.sendOptions.targetYears = [2010];

        component.sendMessage();

        expect(commServiceMock.previewBatch).toHaveBeenCalledWith({ passingYears: [2010], templateCode: 'T1' });
        expect(component.batchPreview()).toEqual({ recipients: 3, optedOut: 1 });
        expect(commServiceMock.sendBatch).not.toHaveBeenCalled();
    });

    it('sends nothing when the confirm dialog is cancelled', () => {
        component.sendOptions.templateCode = 'T1';
        component.sendOptions.targetYears = [2010];
        component.sendMessage();

        component.cancelBatchSend();

        expect(component.batchPreview()).toBeNull();
        expect(commServiceMock.sendBatch).not.toHaveBeenCalled();
    });

    it('shows progress after confirm', () => {
        component.sendOptions.templateCode = 'T1';
        component.sendOptions.targetYears = [2010];
        component.sendMessage();

        vi.useFakeTimers();
        component.confirmBatchSend();
        vi.advanceTimersByTime(0);
        vi.useRealTimers();

        expect(commServiceMock.sendBatch).toHaveBeenCalledWith({ passingYears: [2010], templateCode: 'T1' });
        expect(component.batchPreview()).toBeNull();
        expect(notificationServiceMock.success).toHaveBeenCalledWith(expect.stringContaining('1 opted out'));
        expect(commServiceMock.getBatch).toHaveBeenCalledWith(9);
        expect(component.batchStatus()?.sent).toBe(2);
        expect(component.batchDone()).toBe(true);
        expect(component.batchPercent()).toBe(100);
    });

    it('works out progress from the rows still waiting', () => {
        component.batchStatus.set({ id: 9, status: 'Queued', recipients: 4, pending: 3, sent: 1, failed: 0, skipped: 0, createdAt: '' });
        expect(component.batchPercent()).toBe(25);
        expect(component.batchDone()).toBe(false);
    });

    it('keeps the dialog closed when the preview fails', () => {
        commServiceMock.previewBatch.mockReturnValue(throwError(() => new Error('boom')));
        component.sendOptions.templateCode = 'T1';
        component.sendOptions.targetYears = [2010];

        component.sendMessage();

        expect(component.batchPreview()).toBeNull();
        expect(component.sending()).toBe(false);
        expect(notificationServiceMock.error).toHaveBeenCalled();
    });

    it('should default a new template to the Email channel', () => {
        component.addNewTemplate();
        expect(component.editingTemplate()?.channel).toBe(MessageChannels.Email);
    });

    // Note: this project's vitest config strips every templateUrl to an empty template for all
    // specs (see vitest.config.ts's angular-resource-stripper plugin), so DOM-structure assertions
    // against admin-comm.html are not possible here — these tests check the underlying state
    // (editingTemplate/templates signals, insertVariable's cursor logic) that the template renders from.

    it('should toggle the editing template between channels', () => {
        component.addNewTemplate();
        expect(component.editingTemplate()?.channel).toBe(MessageChannels.Email);

        component.editingTemplate.update(t => t ? { ...t, channel: MessageChannels.Sms } : t);
        expect(component.editingTemplate()?.channel).toBe(MessageChannels.Sms);
    });

    it('should insert a variable placeholder into the SMS body at the cursor', () => {
        component.addNewTemplate();
        component.editingTemplate.update(t => t ? { ...t, channel: MessageChannels.Sms, body: 'AB' } : t);

        component.insertVariable('FullName');

        expect(component.editingTemplate()?.body).toContain('{{FullName}}');
    });

    it('should not throw when inserting a variable into an Email template with no rendered editor', () => {
        component.addNewTemplate();
        // bodyEditor ViewChild is never populated under the stripped test template (no real
        // <app-rich-text-editor> is rendered), so this only proves insertVariable's optional-chain
        // guard holds — real cursor insertion is covered by RichTextEditor's own insertAtCursor.
        expect(() => component.insertVariable('OrgName')).not.toThrow();
    });

    it('should carry the channel through into the loaded templates list', () => {
        component.templates.set([
            { id: 1, channel: MessageChannels.Sms, code: 'SMS1', subject: '', body: 'B', description: 'D' },
            { id: 2, channel: MessageChannels.Email, code: 'EMAIL1', subject: 'S', body: 'B', description: 'D' }
        ]);

        expect(component.filteredTemplates().map(t => t.channel)).toEqual([MessageChannels.Sms, MessageChannels.Email]);
    });
});
