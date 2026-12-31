import { DatePipe } from '@angular/common';
import { Component, Input, OnChanges, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { AppDatePipe } from '../../../core/pipes/app-date.pipe';
import { ElectionsService } from '../../../core/services/elections.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { AdminElectionDto, ElectionPermissionName, PaperCountDto } from '../../../core/models/election.models';
import { API_ENDPOINTS } from '../../../core/constants/app.constants';
import { utcToLocal } from '../../../core/utils/date.util';

// Paper ballots issued, unused and spoiled. One official enters them and a second approves.
@Component({
    selector: 'app-paper-count',
    standalone: true,
    imports: [AppDatePipe, DatePipe, FormsModule],
    templateUrl: './paper-count.html'
})
export class PaperCountCard implements OnChanges {
    private readonly elections = inject(ElectionsService);
    private readonly notify = inject(NotificationService);
    private readonly confirmDialog = inject(ConfirmDialogService);
    readonly text = API_ENDPOINTS.ADMIN_ELECTIONS;
    readonly utcToLocal = utcToLocal;

    @Input({ required: true }) election!: AdminElectionDto;
    // The election the figures were loaded for, so a refreshed object for the same one does not reload.
    private loadedFor: number | null = null;
    record = signal<PaperCountDto | null>(null);
    formError = signal('');
    loadFailed = signal(false);
    saving = signal(false);
    form: { issued: number | null; unused: number | null; spoiled: number | null } = { issued: null, unused: null, spoiled: null };

    get visible(): boolean {
        const open = this.election.phase === 'Polling' || this.election.phase === 'Counting';
        return open && (this.can('Count') || this.can('Declare') || this.can('ViewDashboard'));
    }

    ngOnChanges(): void {
        const id = this.visible ? this.election.id : null;
        if (id === this.loadedFor) return;
        this.loadedFor = id;
        this.record.set(null);
        this.loadFailed.set(false);
        this.formError.set('');
        this.form = { issued: null, unused: null, spoiled: null };
        if (id !== null) this.load(id);
    }

    can(permission: ElectionPermissionName): boolean {
        return !!this.election.myPermissions?.includes(permission);
    }

    reload(): void {
        if (this.loadedFor !== null) this.load(this.loadedFor);
    }

    // A reply for an election that is no longer picked is dropped.
    private load(id: number): void {
        this.elections.getPaperCount(id).subscribe({
            next: record => {
                if (id !== this.loadedFor) return;
                this.loadFailed.set(false);
                this.record.set(record);
                this.form = { issued: record.issued, unused: record.unused, spoiled: record.spoiled };
            },
            // 404 means nothing is entered yet.
            error: (err: { status?: number }) => {
                if (id !== this.loadedFor) return;
                this.record.set(null);
                this.loadFailed.set(err.status !== 404);
            }
        });
    }

    save(): void {
        const { issued, unused, spoiled } = this.form;
        if (this.saving() || !this.can('Count')) return;
        const whole = [issued, unused, spoiled].every(n => n !== null && Number.isInteger(n) && n >= 0);
        if (!whole || unused! + spoiled! > issued!) {
            this.formError.set(this.text.PAPER_COUNT_INVALID);
            return;
        }
        this.formError.set('');
        this.send(this.elections.enterPaperCount(this.election.id, { issued: issued!, unused: unused!, spoiled: spoiled! }), 'Paper count saved.');
    }

    // Sends the saved figures shown above the button, so the server can refuse if they changed since.
    async approve(): Promise<void> {
        const record = this.record();
        if (this.saving() || !record || !this.can('Declare')) return;
        const id = this.election.id;
        const confirmed = await firstValueFrom(this.confirmDialog.confirm({
            title: this.text.PAPER_COUNT_APPROVE_BUTTON,
            message: this.text.PAPER_COUNT_APPROVE_CONFIRM,
            confirmLabel: this.text.PAPER_COUNT_APPROVE_BUTTON
        }));
        if (!confirmed) return;
        const { issued, unused, spoiled } = record;
        this.send(this.elections.approvePaperCount(id, { issued, unused, spoiled }), 'Paper count approved.');
    }

    private send(call: ReturnType<ElectionsService['enterPaperCount']>, message: string): void {
        const id = this.election.id;
        this.saving.set(true);
        call.subscribe({
            next: () => {
                this.saving.set(false);
                this.notify.success(message);
                this.load(id);
            },
            // The global interceptor shows the reason. A 409 means the figures on screen are stale.
            error: (err: { status?: number }) => {
                this.saving.set(false);
                if (err.status === 409) this.load(id);
            }
        });
    }
}
