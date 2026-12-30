import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataGridComponent } from './data-grid.component';

describe('DataGridComponent', () => {
    let fixture: ComponentFixture<DataGridComponent>;
    let component: DataGridComponent;

    const columns = [{ key: 'Name', header: 'Name' }, { key: 'Born', header: 'Born' }];
    const rows = [{ rowIndex: 1, cells: ['Asha', '1990-01-01'] }, { rowIndex: 2, cells: ['Babul', 'soon'] }];

    beforeEach(() => {
        fixture = TestBed.createComponent(DataGridComponent);
        component = fixture.componentInstance;
        fixture.componentRef.setInput('columns', columns);
        fixture.componentRef.setInput('rows', rows);
        fixture.componentRef.setInput('cellErrors', [{ rowIndex: 2, columnKey: 'Born', message: 'Not a date.' }]);
        fixture.componentRef.setInput('editable', true);
        fixture.detectChanges();
    });

    const all = <T extends Element>(selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector)) as T[];

    it('marks a cell that has an error', () => {
        const bad = all<HTMLTableCellElement>('td.cell-error');
        expect(bad.length).toBe(1);
        expect(bad[0].title).toBe('Not a date.');
        expect(bad[0].querySelector('input')!.getAttribute('aria-invalid')).toBe('true');
    });

    it('emits cellEdit with row and column', () => {
        const edit = vi.fn();
        component.cellEdit.subscribe(edit);
        const input = all<HTMLInputElement>('input')[3];
        input.value = '1991-02-03';
        input.dispatchEvent(new Event('change'));
        expect(edit).toHaveBeenCalledWith({ rowIndex: 2, columnKey: 'Born', value: '1991-02-03' });
    });

    it('read-only grid has no inputs', () => {
        fixture.componentRef.setInput('editable', false);
        fixture.detectChanges();
        expect(all('input').length).toBe(0);
        expect(fixture.nativeElement.textContent).toContain('Babul');
    });

    it('emits commit', () => {
        const commit = vi.fn();
        component.commit.subscribe(commit);
        component.submit();
        expect(commit).toHaveBeenCalled();
    });

    it('shows rows with errors first when the file is very large', () => {
        const many = Array.from({ length: 2001 }, (_, i) => ({ rowIndex: i + 1, cells: ['x', 'y'] }));
        fixture.componentRef.setInput('rows', many);
        fixture.componentRef.setInput('cellErrors', [{ rowIndex: 1500, columnKey: 'Born', message: 'Not a date.' }]);
        fixture.detectChanges();
        expect(all('tbody tr').length).toBe(200);
        expect(all('tbody tr')[0].querySelector('th')!.textContent!.trim()).toBe('1501');
        expect(fixture.nativeElement.textContent).toContain('1801 rows are not shown');
    });
});
