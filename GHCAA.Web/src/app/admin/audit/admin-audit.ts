import { ChangeDetectionStrategy, Component, inject, signal, OnInit, computed } from '@angular/core';
import { PageHeaderComponent } from '../../common/page-header/page-header.component';
import { SearchBarComponent } from '../../common/search-bar/search-bar.component';
import { LoadingPanelComponent } from '../../common/loading-panel/loading-panel';
import { CommonModule } from '@angular/common';
import { AppDatePipe } from '../../core/pipes/app-date.pipe';
import { FormsModule } from '@angular/forms';
import { AdminService } from '../../core/services/admin.service';
import { utcToLocal } from '../../core/utils/date.util';

@Component({
    selector: 'app-admin-audit',
    standalone: true,
    imports: [CommonModule, AppDatePipe, FormsModule, PageHeaderComponent, SearchBarComponent, LoadingPanelComponent],
    templateUrl: './admin-audit.html',
    styleUrl: './admin-audit.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class AdminAudit implements OnInit {
  readonly utcToLocal = utcToLocal;
    private adminService = inject(AdminService);

    logs = signal<any[]>([]);
    loading = signal(true);
    searchQuery = signal('');

    filteredLogs = computed(() => {
        const q = this.searchQuery().toLowerCase().trim();
        if (!q) return this.logs();
        return this.logs().filter(log =>
            (log.activityType || '').toLowerCase().includes(q) ||
            (log.description || '').toLowerCase().includes(q) ||
            this.memberLabel(log).toLowerCase().includes(q) ||
            (log.ipAddress || '').toLowerCase().includes(q)
        );
    });

    ngOnInit() {
        this.loadLogs();
    }

    loadLogs() {
        this.loading.set(true);
        this.adminService.getGlobalActivityLog().subscribe({
            next: (data) => {
                this.logs.set(data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    memberLabel(log: any): string {
        return log.member?.fullName || (log.memberId ? `#${log.memberId}` : '');
    }

    getActionIcon(activityType: string | null | undefined): string {
        const icons: [string, string][] = [
            ['login', '🔑'],
            ['payment', '💰'],
            ['email', '✉️'],
            ['update', '📝'],
            ['registration', '🆕'],
            ['delete', '🗑️'],
            ['archive', '🗄️'],
            ['approve', '✅']
        ];
        const type = (activityType || '').toLowerCase();
        return icons.find(([key]) => type.includes(key))?.[1] ?? '📜';
    }
}
