import { Component, computed, inject, signal, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { readSheet } from 'read-excel-file/browser';
import { AdminService } from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';
import { LogoSpinnerComponent } from '../../../common/logo-spinner/logo-spinner';
import { ModalHeaderComponent } from '../../../common/modal-header/modal-header.component';
import {
  DataGridCellEdit,
  DataGridCellError,
  DataGridColumn,
  DataGridComponent,
  DataGridRow,
} from '../../../common/data-grid/data-grid.component';

export interface MemberImportTableCount {
  table: string;
  inserted: number;
  updated: number;
  skipped: number;
}

export interface MemberImportResult {
  successCount: number;
  failureCount: number;
  errors: string[];
  tables: MemberImportTableCount[];
}

/** rowIndex 0 means the whole file, and an empty columnKey means no single column is at fault. */
export type MemberImportCellError = DataGridCellError;

export interface MemberImportPreview {
  columns: DataGridColumn[];
  rows: DataGridRow[];
  errors: MemberImportCellError[];
  canCommit: boolean;
}

// Keys are the table names the API reports (spec 008 FR-5).
const TABLE_LABELS: Record<string, string> = {
  Members: 'Members',
  AcademicRecords: 'Academic records',
  ProfessionalRecords: 'Professional records',
  PaymentHistories: 'Payments',
  Users: 'User accounts',
  UserRoles: 'Member roles',
};

// Member fields a column can be mapped to. The server ignores any name it does not know.
const IMPORT_FIELDS = [
  { value: 'FullName', label: 'Full Name' },
  { value: 'FatherName', label: "Father's Name" },
  { value: 'MotherName', label: "Mother's Name" },
  { value: 'DateOfBirth', label: 'Date of Birth' },
  { value: 'Gender', label: 'Gender' },
  { value: 'BloodGroup', label: 'Blood Group' },
  { value: 'NID', label: 'NID Number' },
  { value: 'MobileNo', label: 'Mobile Number' },
  { value: 'Email', label: 'Email Address' },
  { value: 'PresentAddress', label: 'Present Address' },
  { value: 'PermanentAddress', label: 'Permanent Address' },
  { value: 'TShirtSize', label: 'T-Shirt Size' },
  { value: 'EmergencyContactName', label: 'Emergency Contact Name' },
  { value: 'EmergencyContactRelation', label: 'Emergency Contact Relation' },
  { value: 'EmergencyContactPhone', label: 'Emergency Contact Phone' },
  { value: 'HighestCertificate', label: 'Highest Certificate' },
  { value: 'HighestCertificateGroup', label: 'Highest Certificate Group' },
  { value: 'HighestCertificateSubject', label: 'Highest Certificate Subject' },
  { value: 'HighestCertificatePassingYear', label: 'Highest Certificate Passing Year' },
  { value: 'HSCAdmissionYear', label: 'HSC Admission Year' },
  { value: 'GHCLastCertificate', label: 'GHC Last Certificate' },
  { value: 'GHCLastCertificateGroup', label: 'GHC Last Certificate Group' },
  { value: 'GHCLastCertificateSubject', label: 'GHC Last Certificate Subject' },
  { value: 'GHCLastCertificatePassingYear', label: 'GHC Passing Year (Batch)' },
  { value: 'GHCAdmissionYear', label: 'GHC Admission Year' },
  { value: 'ProfessionalSector', label: 'Professional Sector' },
  { value: 'Designation', label: 'Professional Designation' },
  { value: 'MembershipNumber', label: 'Membership Number' },
  { value: 'MembershipType', label: 'Membership Type' },
  { value: 'Category', label: 'Member Category' },
  { value: 'ID', label: 'System/External ID (For Photos)' },
  { value: 'PaymentAmount', label: 'Payment Amount' },
  { value: 'PaymentTransactionId', label: 'Payment Transaction ID' },
  { value: 'PaymentDate', label: 'Payment Date' },
  { value: 'PaymentCategory', label: 'Payment Category' },
];

@Component({
  selector: 'app-member-import-modal',
  standalone: true,
  imports: [CommonModule, FormsModule, LogoSpinnerComponent, ModalHeaderComponent, DataGridComponent],
  templateUrl: './member-import-modal.component.html',
  styleUrl: './member-import-modal.component.scss'
})
export class MemberImportModalComponent {
  private adminService = inject(AdminService);
  private notify = inject(NotificationService);

  readonly importFields = IMPORT_FIELDS;
  @Output() closed = new EventEmitter<void>();
  /** Emitted after a successful import so the parent can refresh its list. */
  @Output() imported = new EventEmitter<void>();

  importFile = signal<File | null>(null);
  photoFiles = signal<File[]>([]);
  excelHeaders = signal<string[]>([]);
  isImporting = signal(false);
  /** Set after the server answers; the modal then shows the counts instead of closing. */
  result = signal<MemberImportResult | null>(null);
  /** Rows the server refused. Nothing is saved while any are listed. */
  cellErrors = signal<MemberImportCellError[]>([]);
  /** The file as the server read it, with any cells the admin has since changed. */
  preview = signal<MemberImportPreview | null>(null);
  isPreviewing = signal(false);
  columnMapping: Record<string, string> = {};
  defaultValues: Record<string, string> = {};

  private edited = false;
  private previewRequest?: Subscription;

  /** Errors the grid has no cell for. */
  otherErrors = computed(() => {
    const preview = this.preview();
    const keys = new Set(preview?.columns.map(c => c.key));
    const rows = new Set(preview?.rows.map(r => r.rowIndex));
    return this.cellErrors().filter(e => !keys.has(e.columnKey) || !rows.has(e.rowIndex));
  });

  canImport = computed(() =>
    !!this.importFile() && !!this.preview() && !this.isPreviewing() && !this.isImporting() && this.cellErrors().length === 0);

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (file) {
      this.previewRequest?.unsubscribe();
      this.isPreviewing.set(false);
      this.preview.set(null);
      this.edited = false;
      this.cellErrors.set([]);
      this.importFile.set(file);
      this.extractHeaders(file);
    }
  }

  onPhotosSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    this.photoFiles.set(Array.from(input.files ?? []));
  }

  extractHeaders(file: File) {
    readSheet(file).then(rows => {
      const jsonData = rows as unknown[][];
      if (jsonData.length > 0) {
        const headers = (jsonData[0] as any[])
          .filter((h: any) => h != null && String(h).trim() !== '')
          .map((h: any) => String(h).trim());
        this.excelHeaders.set(headers);
        // An empty string selects "Ignore Property"; a missing key would leave the list blank.
        this.columnMapping = Object.fromEntries(IMPORT_FIELDS.map(f => [f.value, '']));
        this._autoMap(headers);
        this.notify.success(`Found ${headers.length} columns in the Excel file.`);
        this.runPreview();
      } else {
        this.notify.warning('The Excel file appears to be empty.');
        this.excelHeaders.set([]);
      }
    }).catch(err => {
      console.error('Excel parse error:', err);
      this.notify.error("Couldn't read that file. Check that it's a valid .xlsx file.");
      this.excelHeaders.set([]);
    });
  }

  /** Asks the server to check the rows again. Nothing is saved. */
  runPreview() {
    if (!this.importFile()) return;

    // An older check still running would overwrite newer edits when it answers.
    this.previewRequest?.unsubscribe();
    this.isPreviewing.set(true);
    this.previewRequest = this.adminService.previewImport(this.buildFormData()).subscribe({
      next: (res: MemberImportPreview) => {
        this.preview.set(res);
        this.cellErrors.set(res.errors ?? []);
        this.isPreviewing.set(false);
      },
      error: (err) => {
        // The rows stay on screen, but Import stays off until a check succeeds.
        this.cellErrors.set([{ rowIndex: 0, columnKey: '', message: err?.error?.detail ?? "The file couldn't be checked." }]);
        this.isPreviewing.set(false);
      }
    });
  }

  onCellEdit(edit: DataGridCellEdit) {
    const preview = this.preview();
    if (!preview) return;

    const column = preview.columns.findIndex(c => c.key === edit.columnKey);
    this.preview.set({
      ...preview,
      rows: preview.rows.map(row => row.rowIndex === edit.rowIndex
        ? { ...row, cells: row.cells.map((cell, i) => i === column ? edit.value : cell) }
        : row)
    });
    this.edited = true;
    this.runPreview();
  }

  private buildFormData(): FormData {
    const formData = new FormData();
    const preview = this.preview();
    if (this.edited && preview) formData.append('ExcelFile', this.toCsv(preview), 'members.csv');
    else formData.append('ExcelFile', this.importFile()!);

    // Invert mapping for backend: ExcelColumnName → SystemPropertyName
    const invertedMapping: Record<string, string> = {};
    Object.entries(this.columnMapping).forEach(([sysProp, excelCol]) => {
      if (excelCol && excelCol !== 'undefined') invertedMapping[excelCol] = sysProp;
    });

    formData.append('ColumnMappingJson', JSON.stringify(invertedMapping));
    formData.append('DefaultValuesJson', JSON.stringify(this.defaultValues));
    return formData;
  }

  // Skipped sheet rows are written as blank lines so errors keep the row numbers of the original file.
  private toCsv(preview: MemberImportPreview): File {
    const line = (cells: string[]) => cells.map(c => `"${c.replace(/"/g, '""')}"`).join(',');
    const rows = new Map(preview.rows.map(r => [r.rowIndex, r.cells]));
    const lines = [line(preview.columns.map(c => c.header))];
    const last = preview.rows.reduce((max, r) => Math.max(max, r.rowIndex), 0);
    for (let i = 1; i <= last; i++) {
      const cells = rows.get(i);
      lines.push(cells ? line(cells) : '');
    }
    return new File([lines.join('\r\n') + '\r\n'], 'members.csv', { type: 'text/csv' });
  }

  executeImport() {
    if (!this.importFile()) return;

    const formData = this.buildFormData();
    this.photoFiles().forEach(f => formData.append('Photos', f));
    this.isImporting.set(true);
    this.cellErrors.set([]);

    this.adminService.importMembers(formData).subscribe({
      next: (res: MemberImportResult) => {
        if (res.successCount > 0) {
          this.notify.success(`Import complete. ${res.successCount} members imported.`);
        } else {
          this.notify.warning('No members were imported. See the messages below.');
        }
        this.isImporting.set(false);
        this.result.set({ ...res, errors: res.errors ?? [], tables: res.tables ?? [] });
        this.imported.emit();
      },
      error: (err) => {
        const rows: MemberImportCellError[] = err?.error?.errors;
        if (Array.isArray(rows) && rows.length > 0) {
          this.cellErrors.set(rows);
          this.notify.error('Nothing was imported. Fix the marked cells and try again.');
        } else {
          this.notify.error(err?.error?.detail ?? 'Import failed. Please check file format.');
        }
        this.isImporting.set(false);
      }
    });
  }

  tableLabel(table: string): string {
    return TABLE_LABELS[table] ?? table;
  }

  private _autoMap(headers: string[]) {
    const normalize = (text: string) => text.toLowerCase().replace(/[^a-z0-9]/g, '');
    const exact = (h: string) => IMPORT_FIELDS.find(f => normalize(f.value) === normalize(h) || normalize(f.label) === normalize(h))?.value;

    // Exact field names go last so a looser guess from another column can't overwrite them.
    headers.filter(h => !exact(h)).forEach(h => {
      const lower = h.toLowerCase();
      if (lower.includes('participant name') || (lower.includes('full') && lower.includes('name')) || lower === 'name') this.columnMapping['FullName'] = h;
      else if (lower.includes('father')) this.columnMapping['FatherName'] = h;
      else if (lower.includes('mother')) this.columnMapping['MotherName'] = h;
      else if (lower.includes('email') || lower.includes('e-mail')) this.columnMapping['Email'] = h;
      else if (lower.includes('mobile') || lower.includes('phone') || lower.includes('cell')) this.columnMapping['MobileNo'] = h;
      else if (lower === 'nid' || lower.includes('national id')) this.columnMapping['NID'] = h;
      else if (lower.includes('highest') && lower.includes('year')) this.columnMapping['HighestCertificatePassingYear'] = h;
      else if (lower.includes('highest') && lower.includes('group')) this.columnMapping['HighestCertificateGroup'] = h;
      else if (lower.includes('highest') && lower.includes('subject')) this.columnMapping['HighestCertificateSubject'] = h;
      else if (lower.includes('batch') || lower.includes('passing year') || lower.includes('session') || lower === 'pass year') this.columnMapping['GHCLastCertificatePassingYear'] = h;
      else if (lower.includes('designation') || lower.includes('position') || lower === 'profession') this.columnMapping['Designation'] = h;
      else if (lower.includes('sector') || lower.includes('profession')) this.columnMapping['ProfessionalSector'] = h;
      else if (lower.includes('blood')) this.columnMapping['BloodGroup'] = h;
      else if (lower.includes('gender') || lower.includes('sex')) this.columnMapping['Gender'] = h;
      else if (lower.includes('dob') || lower.includes('birth')) this.columnMapping['DateOfBirth'] = h;
      else if (lower.includes('present') && lower.includes('address')) this.columnMapping['PresentAddress'] = h;
      else if (lower.includes('permanent') && lower.includes('address')) this.columnMapping['PermanentAddress'] = h;
      else if (lower.includes('address') && !lower.includes('present') && !lower.includes('permanent')) this.columnMapping['PresentAddress'] = h;
      else if (lower.includes('district')) this.columnMapping['PermanentAddress'] = h;
      else if (lower === 'id' || lower === 'sl' || lower === 'serial' || lower.includes('registration')) this.columnMapping['ID'] = h;
      else if (lower.includes('membership') && lower.includes('type')) this.columnMapping['MembershipType'] = h;
      else if (lower.includes('membership') || lower.includes('registration')) this.columnMapping['MembershipNumber'] = h;
      else if (lower.includes('highest') || lower === 'last certificate') this.columnMapping['HighestCertificate'] = h;
      else if (lower === 'group') this.columnMapping['HighestCertificateGroup'] = h;
      else if (lower === 'department') this.columnMapping['HighestCertificateSubject'] = h;
      else if (lower.includes('certificate') && lower.includes('ghc')) this.columnMapping['GHCLastCertificate'] = h;
      else if (lower.includes('emergency') && lower.includes('name')) this.columnMapping['EmergencyContactName'] = h;
      else if (lower.includes('emergency') && lower.includes('relation')) this.columnMapping['EmergencyContactRelation'] = h;
      else if (lower.includes('emergency') && lower.includes('phone')) this.columnMapping['EmergencyContactPhone'] = h;
      else if (lower.includes('hsc') && lower.includes('admission')) this.columnMapping['HSCAdmissionYear'] = h;
      else if (lower.includes('ghc') && lower.includes('admission')) this.columnMapping['GHCAdmissionYear'] = h;
    });
    headers.forEach(h => {
      const field = exact(h);
      if (field) this.columnMapping[field] = h;
    });
  }
}
