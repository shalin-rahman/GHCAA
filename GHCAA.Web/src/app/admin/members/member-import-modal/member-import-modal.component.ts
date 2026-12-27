import { Component, inject, signal, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { readSheet } from 'read-excel-file/browser';
import { AdminService } from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';
import { LogoSpinnerComponent } from '../../../common/logo-spinner/logo-spinner';
import { ModalHeaderComponent } from '../../../common/modal-header/modal-header.component';

export interface SystemProperty {
  value: string;
  label: string;
}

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

export interface MemberImportCellError {
  /** Counts data rows from 1, so the sheet row is one higher. 0 means the whole file. */
  rowIndex: number;
  columnKey: string;
  message: string;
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

@Component({
  selector: 'app-member-import-modal',
  standalone: true,
  imports: [CommonModule, FormsModule, LogoSpinnerComponent, ModalHeaderComponent],
  templateUrl: './member-import-modal.component.html'
})
export class MemberImportModalComponent {
  private adminService = inject(AdminService);
  private notify = inject(NotificationService);

  @Input() systemProperties: SystemProperty[] = [];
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
  columnMapping: Record<string, string> = {};
  defaultValues: Record<string, string> = {};

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (file) {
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
        this.columnMapping = {};
        this._autoMap(headers);
        this.notify.success(`Found ${headers.length} columns in the Excel file.`);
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

  executeImport() {
    const file = this.importFile();
    if (!file) return;

    this.isImporting.set(true);
    this.cellErrors.set([]);
    const formData = new FormData();
    formData.append('ExcelFile', file);
    this.photoFiles().forEach(f => formData.append('Photos', f));

    // Invert mapping for backend: ExcelColumnName → SystemPropertyName
    const invertedMapping: Record<string, string> = {};
    Object.entries(this.columnMapping).forEach(([sysProp, excelCol]) => {
      if (excelCol && excelCol !== 'undefined') invertedMapping[excelCol] = sysProp;
    });

    formData.append('ColumnMappingJson', JSON.stringify(invertedMapping));
    formData.append('DefaultValuesJson', JSON.stringify(this.defaultValues));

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
          this.notify.error('Nothing was imported. Fix the rows listed below and try again.');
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
    headers.forEach(h => {
      const lower = h.toLowerCase();
      if (lower.includes('participant name') || (lower.includes('full') && lower.includes('name')) || lower === 'name') this.columnMapping['FullName'] = h;
      else if (lower.includes('father')) this.columnMapping['FatherName'] = h;
      else if (lower.includes('mother')) this.columnMapping['MotherName'] = h;
      else if (lower.includes('email') || lower.includes('e-mail')) this.columnMapping['Email'] = h;
      else if (lower.includes('mobile') || lower.includes('phone') || lower.includes('cell')) this.columnMapping['MobileNo'] = h;
      else if (lower === 'nid' || lower.includes('national id')) this.columnMapping['NID'] = h;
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
      else if ((lower.includes('highest') && lower.includes('group')) || lower === 'group') this.columnMapping['HighestCertificateGroup'] = h;
      else if ((lower.includes('highest') && lower.includes('subject')) || lower === 'department') this.columnMapping['HighestCertificateSubject'] = h;
      else if (lower.includes('certificate') && lower.includes('ghc')) this.columnMapping['GHCLastCertificate'] = h;
      else if (lower.includes('emergency') && lower.includes('name')) this.columnMapping['EmergencyContactName'] = h;
      else if (lower.includes('emergency') && lower.includes('relation')) this.columnMapping['EmergencyContactRelation'] = h;
      else if (lower.includes('emergency') && lower.includes('phone')) this.columnMapping['EmergencyContactPhone'] = h;
      else if (lower.includes('hsc') && lower.includes('admission')) this.columnMapping['HSCAdmissionYear'] = h;
      else if (lower.includes('ghc') && lower.includes('admission')) this.columnMapping['GHCAdmissionYear'] = h;
    });
  }
}
