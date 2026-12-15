import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ProfileService } from '../../core/services/profile.service';
import { EMAIL_PREFERENCES } from '../../core/constants/app.constants';
import { serverErrorMessage } from '../../core/utils/http.util';

// The page an email's unsubscribe link opens. Loading it turns the mail kind off on the server.
@Component({
  selector: 'app-unsubscribe',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './unsubscribe.html',
  styleUrl: '../verify/verify.scss'
})
export class Unsubscribe implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly profile = inject(ProfileService);
  private token = '';
  label = signal('');
  subscribed = signal<boolean | null>(null);
  busy = signal(false);
  error = signal('');

  ngOnInit(): void {
    this.token = this.route.snapshot.queryParamMap.get('token') ?? '';
    if (!this.token) {
      this.error.set('This link is not valid.');
      return;
    }
    this.busy.set(true);
    this.profile.unsubscribe(this.token).subscribe({
      next: r => this.show(r.kind, r.subscribed),
      error: err => this.fail(err)
    });
  }

  undo(): void {
    this.busy.set(true);
    this.error.set('');
    this.profile.undoUnsubscribe(this.token).subscribe({
      next: r => this.show(r.kind, r.subscribed),
      error: err => this.fail(err)
    });
  }

  private show(kind: string, subscribed: boolean): void {
    const pref = EMAIL_PREFERENCES.find(p => p.kind === kind);
    this.label.set(pref?.label ?? kind);
    this.subscribed.set(subscribed);
    this.busy.set(false);
  }

  private fail(err: unknown): void {
    this.error.set(serverErrorMessage(err, 'Something went wrong. Please try again.'));
    this.busy.set(false);
  }
}
