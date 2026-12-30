import { Component, EventEmitter, Input, OnChanges, Output } from '@angular/core';

export interface DataGridColumn {
    key: string;
    header: string;
}

export interface DataGridRow {
    /** Counts data rows from 1, so the sheet row shown is one higher. */
    rowIndex: number;
    /** In the order of the columns. */
    cells: string[];
}

export interface DataGridCellError {
    rowIndex: number;
    columnKey: string;
    message: string;
}

export interface DataGridCellEdit {
    rowIndex: number;
    columnKey: string;
    value: string;
}

// Past this many rows the browser struggles with one input per cell.
const MAX_ROWS = 2000;
const ROWS_WHEN_LARGE = 200;

@Component({
    selector: 'app-data-grid',
    standalone: true,
    templateUrl: './data-grid.component.html',
    styleUrl: './data-grid.component.scss'
})
export class DataGridComponent implements OnChanges {
    @Input() columns: DataGridColumn[] = [];
    @Input() rows: DataGridRow[] = [];
    @Input() cellErrors: DataGridCellError[] = [];
    @Input() editable = false;
    /** A commit button is shown only when this is set. */
    @Input() commitLabel = '';
    @Input() commitDisabled = false;

    @Output() cellEdit = new EventEmitter<DataGridCellEdit>();
    @Output() commit = new EventEmitter<void>();

    /** A very large file shows only its first rows, the ones with errors ahead of the rest. */
    visibleRows: DataGridRow[] = [];
    hiddenCount = 0;
    private errorMap = new Map<string, string>();

    ngOnChanges() {
        this.errorMap = new Map();
        for (const error of this.cellErrors) {
            const id = `${error.rowIndex}|${error.columnKey}`;
            const earlier = this.errorMap.get(id);
            this.errorMap.set(id, earlier ? `${earlier} ${error.message}` : error.message);
        }

        this.visibleRows = this.rows;
        if (this.rows.length > MAX_ROWS) {
            const bad = new Set(this.cellErrors.map(e => e.rowIndex));
            this.visibleRows = [...this.rows.filter(r => bad.has(r.rowIndex)), ...this.rows.filter(r => !bad.has(r.rowIndex))]
                .slice(0, ROWS_WHEN_LARGE);
        }
        this.hiddenCount = this.rows.length - this.visibleRows.length;
    }

    errorFor(rowIndex: number, columnKey: string): string | null {
        return this.errorMap.get(`${rowIndex}|${columnKey}`) ?? null;
    }

    onChange(rowIndex: number, columnKey: string, event: Event) {
        this.cellEdit.emit({ rowIndex, columnKey, value: (event.target as HTMLInputElement).value });
    }

    submit() {
        this.commit.emit();
    }
}
