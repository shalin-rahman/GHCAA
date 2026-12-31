import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AppDatePipe } from '../../core/pipes/app-date.pipe';
import { NewsService } from '../../core/services/news.service';
import { NewsPost } from '../../core/models/business.models';
import { LoadingPanelComponent } from '../../common/loading-panel/loading-panel';
import { ImgFallbackDirective } from '../../common/directives/img-fallback.directive';
import { LazyImgDirective } from '../../common/directives/lazy-img.directive';
import { OrgConfigService } from '../../core/services/org-config.service';
import { utcToLocal } from '../../core/utils/date.util';

@Component({
  selector: 'app-magazine',
  standalone: true,
  imports: [CommonModule, AppDatePipe, LoadingPanelComponent, ImgFallbackDirective, LazyImgDirective],
  templateUrl: './magazine.html',
  styleUrl: './magazine.scss'
})
export class Magazine implements OnInit {
  readonly utcToLocal = utcToLocal;
  private newsService = inject(NewsService);
  orgConfig = inject(OrgConfigService);

  articles = signal<NewsPost[]>([]);
  loading = signal(true);
  selectedArticle = signal<NewsPost | null>(null);

  ngOnInit() {
    this.newsService.getNews('Magazine').subscribe({
      next: (data) => {
        this.articles.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  selectArticle(article: NewsPost) {
    this.selectedArticle.set(article);
    setTimeout(() => {
      document.getElementById('article-detail')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }, 100);
  }
}
