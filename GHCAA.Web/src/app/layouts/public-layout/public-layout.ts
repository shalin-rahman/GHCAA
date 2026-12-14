import { Component, inject, OnDestroy, ChangeDetectorRef, HostBinding, effect, untracked } from '@angular/core';
import { RouterOutlet, RouterLink, Router, NavigationEnd } from '@angular/router';
import { AppFooter } from '../../common/footer/footer';
import { ThemeService } from '../../core/services/theme.service';
import { CommonModule } from '@angular/common';
import { Title } from '@angular/platform-browser';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { OrgConfigService } from '../../core/services/org-config.service';
import { ImgFallbackDirective } from '../../common/directives/img-fallback.directive';
import { ThemeToggle } from '../../common/theme-toggle/theme-toggle';
import { AuthService } from '../../core/services/auth.service';
import { PageMetaService } from '../../core/services/page-meta.service';

@Component({
  selector: 'app-public-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, AppFooter, CommonModule, ImgFallbackDirective, ThemeToggle],
  templateUrl: './public-layout.html',
  styleUrl: './public-layout.scss'
})
export class PublicLayout implements OnDestroy {
  themeService = inject(ThemeService);
  orgConfigService = inject(OrgConfigService);
  authService = inject(AuthService);
  private pageMeta = inject(PageMetaService);
  private titleService = inject(Title);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);

  @HostBinding('style.background')
  get hostBackground(): string {
    const theme = this.themeService.activeSpecialTheme();
    if (!theme || !theme.sidebarColor) return '';
    return theme.sidebarColor;
  }

  @HostBinding('style.transition')
  get hostTransition(): string { return 'background 0.6s ease'; }

  isMobileMenuOpen = false;
  displayedText = '';
  private _typewriterInterval: ReturnType<typeof setInterval> | null = null;
  private _typewriterTimeout: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    effect(() => {
      const theme = this.themeService.activeSpecialTheme();
      this._clearTimers();

      if (!theme || !theme.announcementText || theme.animationStyle === 'None') {
        this.displayedText = theme?.announcementText ?? '';
        return;
      }

      if (theme.animationStyle === 'Typewriter') {
        this._runTypewriter(theme.announcementText);
      } else {
        this.displayedText = theme.announcementText;
      }
    });

    // 29D.7: takeUntilDestroyed() ties this long-lived router subscription to the
    // component lifecycle so it's torn down on destroy instead of leaking.
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      takeUntilDestroyed()
    ).subscribe(() => {
      this.closeMobileMenu();
      const url = this.router.url;
      let title = 'Home';
      if (url.includes('login')) title = 'Members Login';
      else if (url.includes('register')) title = `Join ${this.orgConfigService.config()?.branding?.shortName}`;
      else if (url.includes('about')) title = 'About Us';
      else if (url.includes('contact')) title = 'Contact Us';
      else if (url.includes('gallery')) title = 'Event Gallery';
      else if (url.includes('events')) title = 'Association Events';
      else if (url.includes('news')) title = 'Latest News';

      this.titleService.setTitle(`${title} | ${this.orgConfigService.config()?.branding?.fullName}`);
      this.pageMeta.update(url);
    });

    // OrgConfig often loads after the first navigation, so JSON-LD is written again once it arrives.
    effect(() => {
      this.orgConfigService.config();
      untracked(() => this.pageMeta.update(this.router.url));
    });
  }

  private _runTypewriter(fullText: string) {
    let i = 0;
    this.displayedText = '';

    const type = () => {
      if (i <= fullText.length) {
        this.displayedText = fullText.substring(0, i);
        this.cdr.markForCheck();
        i++;
        this._typewriterTimeout = setTimeout(type, 60); // 60ms per character
      } else {
        // Pause then restart
        this._typewriterTimeout = setTimeout(() => {
          i = 0;
          this._runTypewriter(fullText);
        }, 3500);
      }
    };
    type();
  }

  private _clearTimers() {
    if (this._typewriterInterval !== null) {
      clearInterval(this._typewriterInterval);
      this._typewriterInterval = null;
    }
    if (this._typewriterTimeout !== null) {
      clearTimeout(this._typewriterTimeout);
      this._typewriterTimeout = null;
    }
  }

  toggleMobileMenu() {
    this.isMobileMenuOpen = !this.isMobileMenuOpen;
  }

  closeMobileMenu() {
    this.isMobileMenuOpen = false;
  }

  ngOnDestroy() {
    this._clearTimers();
  }
}
