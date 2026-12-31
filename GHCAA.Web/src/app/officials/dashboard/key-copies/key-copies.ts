import { Component, EventEmitter, Input, Output, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AppDatePipe } from '../../../core/pipes/app-date.pipe';
import { DatePipe } from '@angular/common';
import { ElectionsService } from '../../../core/services/elections.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ElectionKeyCopyDto } from '../../../core/models/election.models';
import { API_ENDPOINTS } from '../../../core/constants/app.constants';
import { utcToLocal } from '../../../core/utils/date.util';

// Who holds a copy of the returning officer's key, and the button a holder uses to confirm theirs.
@Component({
    selector: 'app-key-copies',
    standalone: true,
    imports: [AppDatePipe, DatePipe],
    templateUrl: './key-copies.html'
})
export class KeyCopiesCard {
    private readonly elections = inject(ElectionsService);
    private readonly notify = inject(NotificationService);
    private readonly confirmDialog = inject(ConfirmDialogService);
    readonly text = API_ENDPOINTS.ADMIN_ELECTIONS;
    readonly utcToLocal = utcToLocal;

    @Input({ required: true }) electionId!: number;
    @Input() copies: ElectionKeyCopyDto[] = [];
    @Output() changed = new EventEmitter<void>();
    saving = signal(false);

    async confirm(): Promise<void> {
        if (this.saving()) return;
        const confirmed = await firstValueFrom(this.confirmDialog.confirm({
            title: this.text.KEY_COPY_CONFIRM_TITLE,
            message: this.text.KEY_COPY_CONFIRM_MESSAGE,
            confirmLabel: this.text.KEY_COPY_CONFIRM_BUTTON
        }));
        if (!confirmed) return;

        this.saving.set(true);
        this.elections.confirmKeyCopy(this.electionId).subscribe({
            next: () => {
                this.saving.set(false);
                this.notify.success('Recorded in the audit log.');
                this.changed.emit();
            },
            // A 409 means the copy was already confirmed or the key was replaced, so the list reloads.
            error: (err: { status?: number }) => {
                this.saving.set(false);
                if (err.status === 409) this.changed.emit();
            }
        });
    }
}
