import { Component, ChangeDetectionStrategy, inject, signal, OnInit, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AppDatePipe } from '../../core/pipes/app-date.pipe';
import { FormsModule } from '@angular/forms';
import { ImgFallbackDirective } from '../../common/directives/img-fallback.directive';
import { LazyImgDirective } from '../../common/directives/lazy-img.directive';
import { safeImageUrl } from '../../core/utils/image.util';
import { NewsService } from '../../core/services/news.service';
import { NewsPost } from '../../core/models/business.models';
import { NotificationService } from '../../core/services/notification.service';
import { ARTICLE_CATEGORIES, SUBMISSION_STATUS_MAP } from '../../core/constants/app.constants';
import { LoadingPanelComponent } from '../../common/loading-panel/loading-panel';
import { PageHeaderComponent } from '../../common/page-header/page-header.component';
import { SearchBarComponent } from '../../common/search-bar/search-bar.component';
import { ModalHeaderComponent } from '../../common/modal-header/modal-header.component';
import { utcToLocal } from '../../core/utils/date.util';

@Component({
  selector: 'app-article-approval',
  standalone: true,
  imports: [CommonModule, AppDatePipe, FormsModule, LoadingPanelComponent, PageHeaderComponent, SearchBarComponent, ImgFallbackDirective, LazyImgDirective, ModalHeaderComponent],
  templateUrl: './article-approval.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './article-approval.scss'
})
export class ArticleApproval implements OnInit {
  readonly utcToLocal = utcToLocal;
  private newsService = inject(NewsService);
  private notify = inject(NotificationService);

  pendingArticles = signal<NewsPost[]>([]);
  loading = signal(true);
  selectedArticle = signal<NewsPost | null>(null);
  rejectReason = signal('');
  isProcessing = signal(false);
  searchQuery = signal('');

  filteredArticles = computed(() => {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return this.pendingArticles();
    return this.pendingArticles().filter(a =>
      (a.title || '').toLowerCase().includes(q) ||
      ((a as any).authorName || '').toLowerCase().includes(q) ||
      ((a as any).articleCategory || '').toLowerCase().includes(q)
    );
  });

  ngOnInit() {
    this.loadPending();
  }

  loadPending() {
    this.loading.set(true);
    this.newsService.getPendingSubmissions().subscribe({
      next: (data) => {
        this.pendingArticles.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.pendingArticles.set([]);
        this.loading.set(false);
      }
    });
  }

  viewArticle(article: NewsPost) {
    this.selectedArticle.set(article);
    this.rejectReason.set('');
  }

  approve() {
    const article = this.selectedArticle();
    if (!article) return;

    this.isProcessing.set(true);
    this.newsService.approveSubmission(article.id).subscribe({
      next: () => {
        this.notify.success('Article approved and published');
        this.selectedArticle.set(null);
        this.loadPending();
        this.isProcessing.set(false);
      },
      error: () => {
        this.notify.error('Approval failed');
        this.isProcessing.set(false);
      }
    });
  }

  reject() {
    const article = this.selectedArticle();
    if (!article || !this.rejectReason()) {
      this.notify.warning('Please provide a reason for rejection');
      return;
    }

    this.isProcessing.set(true);
    this.newsService.rejectSubmission(article.id, this.rejectReason()).subscribe({
      next: () => {
        this.notify.success('Article rejected');
        this.selectedArticle.set(null);
        this.loadPending();
        this.isProcessing.set(false);
      },
      error: () => {
        this.notify.error('Rejection failed');
        this.isProcessing.set(false);
      }
    });
  }

  safeImg(url?: string | null): string {
    return safeImageUrl(url, '/assets/placeholders/image-placeholder.svg');
  }
}
