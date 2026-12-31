import { CommonModule } from '@angular/common';
import { Component, Input, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API_ENDPOINTS } from '../../../core/constants/app.constants';
import { ElectionLimits } from '../../../core/models/election.models';
import { OrgConfigService } from '../../../core/services/org-config.service';

/** The three per-election limits, shared by the create and edit forms. Empty means "use the organisation default". */
@Component({
    selector: 'app-election-limit-fields',
    standalone: true,
    imports: [CommonModule, FormsModule],
    templateUrl: './election-limit-fields.html',
    styleUrls: ['./election-limit-fields.scss']
})
export class ElectionLimitFields {
    private orgConfig = inject(OrgConfigService);

    @Input({ required: true }) limits!: ElectionLimits;
    /** Keeps the ids apart when more than one form is on the page. */
    @Input({ required: true }) idSuffix!: string | number;

    readonly text = API_ENDPOINTS.ADMIN_ELECTIONS;

    defaults() {
        return this.orgConfig.config()?.elections;
    }
}
