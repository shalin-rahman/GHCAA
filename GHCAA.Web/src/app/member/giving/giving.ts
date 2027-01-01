import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AppDatePipe } from '../../core/pipes/app-date.pipe';
import { RouterLink } from '@angular/router';
import { CampaignService } from '../../core/services/campaign.service';
import { CampaignPledge } from '../../core/models/business.models';
import { LoadingPanelComponent } from '../../common/loading-panel/loading-panel';
import { getPledgeStatusLabel, getPledgeStatusClass } from '../../core/constants/app.constants';
import { AppCurrencyPipe } from '../../core/pipes/app-currency.pipe';
import { PageHeaderComponent } from '../../common/page-header/page-header.component';
import { utcToLocal } from '../../core/utils/date.util';

@Component({
    selector: 'app-giving',
    standalone: true,
    imports: [CommonModule, AppDatePipe, RouterLink, LoadingPanelComponent, AppCurrencyPipe, PageHeaderComponent],
    templateUrl: './giving.html',
    styleUrl: './giving.scss'
})
export class Giving implements OnInit {
  readonly utcToLocal = utcToLocal;
    private campaignService = inject(CampaignService);
    getPledgeStatusLabel = getPledgeStatusLabel;
    getPledgeStatusClass = getPledgeStatusClass;

    loading = signal(true);
    pledges = signal<CampaignPledge[]>([]);

    ngOnInit() {
        this.campaignService.getMyPledges().subscribe({
            next: (data) => { this.pledges.set(data); this.loading.set(false); },
            error: () => this.loading.set(false)
        });
    }

    totalGiven(): number {
        return this.pledges().reduce((sum, p) => sum + p.amountReceived, 0);
    }
}
