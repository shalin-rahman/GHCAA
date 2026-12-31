import { Component, Input, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AppDatePipe } from '../../../core/pipes/app-date.pipe';
import { AmendmentProposal, ConstitutionService } from '../../../core/services/constitution.service';
import { utcToLocal } from '../../../core/utils/date.util';
import { serverErrorMessage } from '../../../core/utils/http.util';

/** One open amendment and the member's vote on it. Several can be open at once, each with its own state. */
@Component({
    selector: 'app-amendment-vote',
    standalone: true,
    imports: [AppDatePipe, DatePipe, FormsModule],
    templateUrl: './amendment-vote.html',
    styleUrl: './amendment-vote.scss'
})
export class AmendmentVote {
    private constitutionService = inject(ConstitutionService);

    @Input({ required: true }) amendment!: AmendmentProposal;

    /** Optional remarks submitted alongside the vote; the endpoint stores them verbatim. */
    voteComments = signal('');
    /** The choice being submitted, so the pressed button can show its own busy state. */
    pendingChoice = signal<boolean | null>(null);
    voteOutcome = signal<'none' | 'recorded' | 'rejected'>('none');
    voteMessage = signal('');

    get closesOn(): Date | null {
        return utcToLocal(this.amendment.votingClosesOn);
    }

    /** The server decides who may vote and allows one vote each, so a refusal is shown in place. */
    castVote(isFor: boolean) {
        if (this.pendingChoice() !== null || this.voteOutcome() === 'recorded') return;

        this.pendingChoice.set(isFor);
        const comments = this.voteComments().trim();

        this.constitutionService.vote(this.amendment.id, isFor, comments || undefined).subscribe({
            next: res => {
                this.pendingChoice.set(null);
                this.voteOutcome.set('recorded');
                this.voteMessage.set(res?.message || 'Your vote has been recorded.');
            },
            error: err => {
                this.pendingChoice.set(null);
                this.voteOutcome.set('rejected');
                this.voteMessage.set(serverErrorMessage(err, 'Your vote could not be recorded.'));
            }
        });
    }
}
