import { describe, expect, it } from 'vitest';
import { EMPTY_COLUMN_CLASS, hideEmptyColumns } from './table-columns';

function build(html: string): HTMLTableElement {
  const host = document.createElement('div');
  host.innerHTML = `<table class="data-table">${html}</table>`;
  return host.querySelector('table')!;
}

const head = '<thead><tr><th>Name</th><th>Note</th><th></th></tr></thead>';

describe('hideEmptyColumns', () => {
  it('hides a column when every body cell is empty', () => {
    const t = build(`${head}<tbody><tr><td>Ann</td><td> </td><td><button>Edit</button></td></tr>
      <tr><td>Bob</td><td></td><td><button>Edit</button></td></tr></tbody>`);
    hideEmptyColumns(t);
    expect(t.querySelectorAll('th.' + EMPTY_COLUMN_CLASS).length).toBe(1);
    expect(t.tHead!.rows[0].cells[1].classList.contains(EMPTY_COLUMN_CLASS)).toBe(true);
    expect(t.tBodies[0].rows[1].cells[1].classList.contains(EMPTY_COLUMN_CLASS)).toBe(true);
  });

  it('treats an empty badge as an empty cell', () => {
    const t = build(`${head}<tbody><tr><td>Ann</td><td><span class="badge"></span></td><td><a>x</a></td></tr></tbody>`);
    hideEmptyColumns(t);
    expect(t.tHead!.rows[0].cells[1].classList.contains(EMPTY_COLUMN_CLASS)).toBe(true);
  });

  it('keeps a column that has one value', () => {
    const t = build(`${head}<tbody><tr><td>Ann</td><td></td><td><a>x</a></td></tr>
      <tr><td>Bob</td><td>Late</td><td><a>x</a></td></tr></tbody>`);
    hideEmptyColumns(t);
    expect(t.querySelectorAll('.' + EMPTY_COLUMN_CLASS).length).toBe(0);
  });

  it('brings the column back when data arrives', () => {
    const t = build(`${head}<tbody><tr><td>Ann</td><td></td><td><a>x</a></td></tr></tbody>`);
    hideEmptyColumns(t);
    expect(t.querySelectorAll('th.' + EMPTY_COLUMN_CLASS).length).toBe(1);
    t.tBodies[0].rows[0].cells[1].textContent = 'Now set';
    hideEmptyColumns(t);
    expect(t.querySelectorAll('.' + EMPTY_COLUMN_CLASS).length).toBe(0);
  });

  it('leaves a table with a merged empty-state row alone', () => {
    const t = build(`${head}<tbody><tr><td colspan="3">No rows</td></tr></tbody>`);
    hideEmptyColumns(t);
    expect(t.querySelectorAll('.' + EMPTY_COLUMN_CLASS).length).toBe(0);
  });

  it('respects data-keep-columns', () => {
    const t = build(`${head}<tbody><tr><td>Ann</td><td></td><td><a>x</a></td></tr></tbody>`);
    t.setAttribute('data-keep-columns', '');
    hideEmptyColumns(t);
    expect(t.querySelectorAll('.' + EMPTY_COLUMN_CLASS).length).toBe(0);
  });
});
