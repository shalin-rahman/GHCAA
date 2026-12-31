import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { AppDatePipe } from '../../core/pipes/app-date.pipe';
import { RouterLink } from '@angular/router';
import { AlertService } from '../../core/services/alert.service';
import { ProfileService } from '../../core/services/profile.service';
import { EventsService } from '../../core/services/events.service';
import { NetworkingService } from '../../core/services/networking.service';
import { NewsService } from '../../core/services/news.service';
import { ElectionsService } from '../../core/services/elections.service';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ImgFallbackDirective } from '../../common/directives/img-fallback.directive';
import { LazyImgDirective } from '../../common/directives/lazy-img.directive';
import { Icon } from '../../common/icon/icon';
import { LoadingPanelComponent } from '../../common/loading-panel/loading-panel';
import { PageHeaderComponent } from '../../common/page-header/page-header.component';
import { getMembershipTypeLabel } from '../../core/constants/app.constants';
import { ElectionAppointmentDto } from '../../core/models/election.models';
import { utcToLocal } from '../../core/utils/date.util';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, AppDatePipe, RouterLink, DatePipe, Icon, ImgFallbackDirective, LazyImgDirective, LoadingPanelComponent, PageHeaderComponent],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss'
})
export class Dashboard implements OnInit {
  readonly utcToLocal = utcToLocal;
  alertService = inject(AlertService);
  private profileService = inject(ProfileService);
  private eventsService = inject(EventsService);
  private networkingService = inject(NetworkingService);
  private newsService = inject(NewsService);
  private electionsService = inject(ElectionsService);

  profile = signal<any>(null);
  eventCount = signal<number>(0);
  recentMembers = signal<any[]>([]);
  recentNews = signal<any[]>([]);
  upcomingEvents = signal<any[]>([]);
  pendingRows = signal<{ label: string; count: number; link: string }[]>([]);
  loading = signal(true);

  get profileCompletion(): number {
    return this.profile()?.profileCompletionPercentage ?? 0;
  }
  get contributionPoints(): number {
    return this.profile()?.contributionPoints ?? 0;
  }
  get memberRank(): string {
    return this.profile()?.rank ?? '—';
  }

  private mapPendingRows(pending: any, appointments: ElectionAppointmentDto[]): { label: string; count: number; link: string }[] {
    const awaiting = appointments.filter(a => !a.acceptedAt).length;
    const appointmentRow = { label: 'Election appointments awaiting your answer', count: awaiting, link: '/officials/my-appointments' };
    if (!pending) return awaiting > 0 ? [appointmentRow] : [];
    const countOf = (list: any): number => Array.isArray(list) ? list.length : 0;

    return [
      { label: 'Article submissions awaiting review', count: countOf(pending.news ?? pending.News), link: '/portal/articles' },
      { label: 'Job postings awaiting review', count: countOf(pending.pendingJobPostings ?? pending.PendingJobPostings), link: '/portal/jobs' },
      { label: 'Event registrations awaiting approval', count: countOf(pending.pendingEventRegistrations ?? pending.PendingEventRegistrations), link: '/portal/events' },
      { label: 'Family-link requests awaiting response', count: countOf(pending.familyLinkRequestsSent ?? pending.FamilyLinkRequestsSent), link: '/portal/requests' },
      { label: 'Mentorship requests awaiting response', count: countOf(pending.mentorshipRequestsSent ?? pending.MentorshipRequestsSent), link: '/portal/requests' },
      appointmentRow,
    ].filter(row => row.count > 0);
  }

  ngOnInit() {
    this.alertService.loadNotifications();

    forkJoin({
      profile: this.profileService.getProfile().pipe(catchError(() => of(null))),
      events: this.eventsService.getEvents().pipe(catchError(() => of([]))),
      members: this.networkingService.getRecentlyJoined(6).pipe(catchError(() => of({items:[]}))),
      news: this.newsService.getNews(undefined, true).pipe(catchError(() => of([]))),
      pending: this.profileService.getMyPendingSummary().pipe(catchError(() => of(null))),
      appointments: this.electionsService.getMyAppointments().pipe(catchError(() => of([] as ElectionAppointmentDto[])))
    }).subscribe({
      next: ({ profile, events, members, news, pending, appointments }) => {
        this.profile.set(profile);
        this.pendingRows.set(this.mapPendingRows(pending, appointments));

        const upcoming = (events as any[]).filter(e => new Date(e.startDate) >= new Date());
        this.eventCount.set(upcoming.length);
        this.upcomingEvents.set(
          upcoming.sort((a,b) => new Date(a.startDate).getTime() - new Date(b.startDate).getTime()).slice(0, 3)
        );

        const membersData = members as any;
        this.recentMembers.set(membersData?.items || membersData || []);

        const sortedNews = [...(news as any[])]
          .sort((a, b) => new Date(b.publishedAt || b.createdAt).getTime() - new Date(a.publishedAt || a.createdAt).getTime())
          .slice(0, 3);
        this.recentNews.set(sortedNews);

        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  // 35.2: same defect as 35.1 — the local map labelled index 6 'Life' when the domain enum's
  // member 6 is Guest. Delegates to the shared helper; the label already includes " Member".
  getMembershipType = getMembershipTypeLabel;

  getStatusLabel(status: any): string {
    const labels: Record<number, string> = {
      0: 'Pending', 1: 'Active', 2: 'Inactive', 3: 'Resigned', 4: 'Terminated'
    };
    return labels[status as number] || 'Unknown';
  }
}
