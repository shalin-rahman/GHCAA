import { Component, EventEmitter, Input, OnChanges, Output, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ElectionsService } from '../../../core/services/elections.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { OrgConfigService } from '../../../core/services/org-config.service';
import { AdminElectionDto, DEFAULT_ELECTION_SETTINGS } from '../../../core/models/election.models';
import { API_ENDPOINTS } from '../../../core/constants/app.constants';

// Asks for more polling time. A second person approves it on the approvals card.
@Component({
    selector: 'app-polling-extension',
    standalone: true,
    imports: [FormsModule],
    templateUrl: './polling-extension.html'
})
export class PollingExtensionCard implements OnChanges {
    private readonly elections = inject(ElectionsService);
    private readonly confirmDialog = inject(ConfirmDialogService);
    private readonly orgConfig = inject(OrgConfigService);
    readonly text = API_ENDPOINTS.ADMIN_ELECTIONS;

    @Input({ required: true }) election!: AdminElectionDto;
    @Output() requested = new EventEmitter<void>();

    get visible(): boolean {
        return this.election.phase === 'Polling' && !!this.election.myPermissions?.includes('ChangePhase');
    }

    get used(): number {
        return this.election.pollingExtensionCount ?? 0;
    }

    get left(): number {
        const max = this.election.maxPollingExtensions
            ?? this.orgConfig.config()?.elections?.maxPollingExtensions
            ?? DEFAULT_ELECTION_SETTINGS.maxPollingExtensions;
        return Math.max(0, max - this.used);
    }

    get maxHours(): number {
        return this.election.maxExtensionHours
            ?? this.orgConfig.config()?.elections?.maxExtensionHours
            ?? DEFAULT_ELECTION_SETTINGS.maxExtensionHours;
    }

    // Holds the election it was sent for, so switching elections does not carry the note over.
    sentFor = signal<number | null>(null);
    saving = signal(false);
    hours: number | null = null;
    reason = '';
    private shownFor: number | null = null;

    ngOnChanges(): void {
        if (this.election.id === this.shownFor) return;
        this.shownFor = this.election.id;
        this.hours = null;
        this.reason = '';
    }

    valid(): boolean {
        const hours = this.hours;
        return hours !== null && Number.isInteger(hours) && hours >= 1 && hours <= this.maxHours && !!this.reason.trim();
    }

    async request(): Promise<void> {
        if (this.saving() || !this.valid()) return;
        const id = this.election.id;
        const hours = this.hours!;
        const reason = this.reason.trim();
        const confirmed = await firstValueFrom(this.confirmDialog.confirm({
            title: this.text.EXTENSION_TITLE,
            message: this.text.EXTENSION_CONFIRM(hours),
            confirmLabel: this.text.EXTENSION_BUTTON
        }));
        if (!confirmed) return;

        this.saving.set(true);
        this.elections.requestPollingExtension(id, hours, reason).subscribe({
            next: () => {
                this.saving.set(false);
                this.sentFor.set(id);
                this.hours = null;
                this.reason = '';
                this.requested.emit();
            },
            // The global interceptor shows the server's reason.
            error: () => this.saving.set(false)
        });
    }
}
