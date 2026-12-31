import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AppDatePipe } from '../../core/pipes/app-date.pipe';
import { FormsModule } from '@angular/forms';
import { LedgerService } from '../../core/services/ledger.service';
import { FinancialRecord, LedgerSummary } from '../../core/models/business.models';
import { NotificationService } from '../../core/services/notification.service';
import { ExportButtonsComponent } from '../../common/export-buttons/export-buttons.component';
import { PaginationComponent } from '../../common/pagination/pagination.component';
import { PageHeaderComponent } from '../../common/page-header/page-header.component';
import { SearchBarComponent } from '../../common/search-bar/search-bar.component';
import { ExportUtil } from '../../core/utils/export.util';
import { fetchAllPages } from '../../core/utils/paging.util';
import { firstValueFrom } from 'rxjs';
import { EXPORT_PAGE_SIZE, LEDGER_REVERSAL_REASON, FINANCIAL_CATEGORY_OPTIONS, LEDGER_CATEGORIES_BY_TYPE, getFinancialCategoryLabel } from '../../core/constants/app.constants';
import { LoadingPanelComponent } from '../../common/loading-panel/loading-panel';
import { toWireDate, toDisplayDate, parseDisplayDate } from '../../core/utils/date.util';
import { OrgConfigService } from '../../core/services/org-config.service';
import { AppCurrencyPipe } from '../../core/pipes/app-currency.pipe';
import { AppDateInputComponent } from '../../common/date-input/date-input.component';
import { ModalHeaderComponent } from '../../common/modal-header/modal-header.component';
import { serverErrorMessage } from '../../core/utils/http.util';
import { visibleLength } from '../../core/utils/text.util';

@Component({
  selector: 'app-ledger',
  standalone: true,
  imports: [CommonModule, AppDatePipe, FormsModule, ExportButtonsComponent, PaginationComponent, LoadingPanelComponent, PageHeaderComponent, SearchBarComponent, AppCurrencyPipe, AppDateInputComponent, ModalHeaderComponent],
  templateUrl: './ledger.html',
  styleUrl: './ledger.scss'
})
export class Ledger implements OnInit {
  private ledgerService = inject(LedgerService);
  private notify = inject(NotificationService);
  orgConfig = inject(OrgConfigService);

  transactions = signal<FinancialRecord[]>([]);
  summary = signal<LedgerSummary | null>(null);
  // 54.3: FinancialLedgerService.GetSummaryAsync already groups every record by
  // RecordType+FinancialCategory server-side — this just filters that existing data to the
  // Income half for display; no new backend call.
  incomeByCategory = computed(() => (this.summary()?.details ?? []).filter(d => d.type === 'Income'));
  loading = signal(true);
  showForm = signal(false);
  submitting = signal(false);
  isExporting = signal(false);

  readonly reasonMax = LEDGER_REVERSAL_REASON.MAX;
  reversing = signal<FinancialRecord | null>(null);
  reverseReason = signal('');
  reverseError = signal('');
  canReverse = computed(() => visibleLength(this.reverseReason()) >= LEDGER_REVERSAL_REASON.MIN_VISIBLE
    && this.reverseReason().trim().length <= LEDGER_REVERSAL_REASON.MAX
    && !this.submitting());
  // Covers the loaded page. The API refuses a second reversal whichever page it is on.
  private reversedIds = computed(() => new Set(this.transactions().map(t => t.reversesRecordId)));

  // Pagination & Filtering
  currentPage = signal(1);
  pageSize = signal(10);
  totalItems = signal(0);
  totalPages = signal(1);
  searchQuery = signal('');
  typeFilter = signal<any>(null);

  // PDF Export Config
  pdfHeaders = ['Date', 'Type', 'Category', 'Reference', 'Description', 'Amount'];
  pdfMapper = (r: any) => [
    toDisplayDate(r.date, this.orgConfig.dateFormat()),
    r.recordType === 'Income' ? 'Income' : 'Expense',
    this.getCategoryName(r.financialCategory),
    r.reference || '—',
    r.description,
    r.amount.toLocaleString()
  ];


  formatDateToDMY(d: any) {
    return toDisplayDate(d, this.orgConfig.dateFormat());
  }

  newRecord: any = {
    date: this.formatDateToDMY(new Date()),
    amount: 1000,
    recordType: 'Income',
    financialCategory: 'MembershipFee',
    description: '',
    reference: '',
    year: new Date().getFullYear()
  };


  categoryOptions(): { value: string; label: string }[] {
    const allowed = LEDGER_CATEGORIES_BY_TYPE[this.newRecord.recordType as 'Income' | 'Expense'] ?? [];
    return FINANCIAL_CATEGORY_OPTIONS.filter(o => allowed.includes(o.value));
  }

  onTypeChange() {
    if (!this.categoryOptions().some(o => o.value === this.newRecord.financialCategory)) {
      this.newRecord.financialCategory = this.categoryOptions()[0]?.value ?? 'Other';
    }
  }

  ngOnInit() {
    this.loadData();
  }

  loadData() {
    const year = new Date().getFullYear();
    this.loading.set(true);
    // 29F.2: surface HTTP failures instead of failing silently
    this.ledgerService.getSummary(year).subscribe({
      next: s => this.summary.set(s),
      error: () => this.notify.error('Failed to load ledger summary.')
    });
    
    const params: any = {
      page: this.currentPage(),
      pageSize: this.pageSize(),
      year: year,
      search: this.searchQuery()
    };
    if (this.typeFilter() !== null) params.type = this.typeFilter();


    this.ledgerService.getRecords(params).subscribe({
      next: (res: any) => {
        this.transactions.set(res.items);
        this.totalItems.set(res.totalItems);
        this.totalPages.set(res.totalPages);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  onFilterChange() {
    this.currentPage.set(1);
    this.loadData();
  }

  async handleExport(format: string) {
    this.isExporting.set(true);
    const params: any = {
      pageSize: EXPORT_PAGE_SIZE,
      year: new Date().getFullYear(),
      search: this.searchQuery()
    };
    if (this.typeFilter() !== null) params.type = this.typeFilter();

    try {
      const data: any[] = await fetchAllPages(page =>
        firstValueFrom(this.ledgerService.getRecords({ ...params, page })));
      if (format === 'excel') ExportUtil.toExcel(data, 'ghcaa_ledger');
      if (format === 'csv') ExportUtil.toCsv(data, 'ghcaa_ledger');
      if (format === 'pdf') {
        const pData = data.map(this.pdfMapper);
        ExportUtil.toPdf(this.pdfHeaders, pData, 'ghcaa_ledger', 'Financial Ledger Export');
      }
    } catch {
      // The export just stops; the list on screen is unchanged.
    } finally {
      this.isExporting.set(false);
    }
  }

  getCategoryName(id: any): string {
    return getFinancialCategoryLabel(id);
  }

  signedAmount(record: FinancialRecord): number {
    return record.recordType === 'Expense' ? -record.amount : record.amount;
  }

  isReversible(record: FinancialRecord): boolean {
    return !record.paymentHistoryId && !record.reversesRecordId && !this.reversedIds().has(record.id);
  }

  // Why an entry has no Reverse button. The API refuses to reverse a payment's entry here.
  irreversibleLabel(record: FinancialRecord): string {
    if (record.reversesRecordId) return 'Reversal';
    return this.reversedIds().has(record.id) ? 'Reversed' : 'Payment';
  }

  openReverse(record: FinancialRecord) {
    this.reversing.set(record);
    this.reverseReason.set('');
    this.reverseError.set('');
  }

  closeReverse() {
    if (!this.submitting()) this.reversing.set(null);
  }

  reverse() {
    const record = this.reversing();
    if (!record || !this.canReverse()) return;
    this.submitting.set(true);
    this.reverseError.set('');
    this.ledgerService.reverseRecord(record.id, this.reverseReason().trim()).subscribe({
      next: () => {
        this.submitting.set(false);
        this.reversing.set(null);
        this.notify.success('Entry reversed. Both entries stay in the ledger.');
        this.loadData();
      },
      error: err => {
        this.submitting.set(false);
        this.reverseError.set(serverErrorMessage(err, 'Could not reverse the entry. Please try again.'));
      }
    });
  }

  addRecord() {
    this.submitting.set(true);
    // Ensure year is correct based on date (parse dd-MM-yyyy safely)
    const recordDate = parseDisplayDate(this.newRecord.date);
    const payload = {
      ...this.newRecord,
      date: toWireDate(this.newRecord.date),
      year: recordDate ? recordDate.getFullYear() : this.newRecord.year
    };

    this.ledgerService.addRecord(payload).subscribe({
      next: () => {
        this.notify.success('Financial transaction recorded successfully.');
        this.submitting.set(false);
        this.showForm.set(false);
        this.loadData();
      },
      error: () => {
        this.submitting.set(false);
        this.notify.error('Failed to save transaction. Please check your data.');
      }
    });
  }
}
