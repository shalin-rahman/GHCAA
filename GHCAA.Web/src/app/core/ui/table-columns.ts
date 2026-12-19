export const EMPTY_COLUMN_CLASS = 'col-empty';

const TABLE_SELECTOR = '.data-table, .admin-table, .history-table, .table-wrap > table, .table-container > table';
const CONTENT_SELECTOR = 'img, svg, button, input, select, textarea, a, canvas, video, i, [class*="icon"]';

function isStyledTable(table: HTMLTableElement): boolean {
  return table.matches(TABLE_SELECTOR) || table.closest('.data-table, .admin-table, .history-table') !== null;
}

function cellHasContent(cell: Element): boolean {
  if ((cell.textContent ?? '').trim() !== '') return true;
  if (cell.querySelector(CONTENT_SELECTOR)) return true;
  return Array.from(cell.querySelectorAll('*')).some(el => el.tagName.includes('-'));
}

/** Hides every column whose body cells are all empty. Tables with merged cells are left alone. */
export function hideEmptyColumns(table: HTMLTableElement): void {
  table.querySelectorAll('.' + EMPTY_COLUMN_CLASS).forEach(el => el.classList.remove(EMPTY_COLUMN_CLASS));
  if (table.hasAttribute('data-keep-columns') || table.querySelector('[colspan], [rowspan]')) return;

  const rows = Array.from(table.tBodies).flatMap(body => Array.from(body.rows));
  if (rows.length === 0) return;

  const headerCells = table.tHead?.rows[0]?.cells;
  const columns = headerCells?.length ?? Math.max(...rows.map(r => r.cells.length));
  if (rows.some(r => r.cells.length !== columns)) return;

  for (let i = 0; i < columns; i++) {
    if (rows.some(r => cellHasContent(r.cells[i]))) continue;
    headerCells?.[i]?.classList.add(EMPTY_COLUMN_CLASS);
    rows.forEach(r => r.cells[i].classList.add(EMPTY_COLUMN_CLASS));
  }
}

export function applyEmptyColumns(root: ParentNode = document): void {
  root.querySelectorAll('table').forEach(t => {
    if (isStyledTable(t)) hideEmptyColumns(t);
  });
}

/** Re-checks every styled table after the DOM changes, so late data brings a column back. */
export function initEmptyColumns(): void {
  if (typeof document === 'undefined' || typeof MutationObserver === 'undefined') return;
  let queued = false;
  const run = () => {
    queued = false;
    applyEmptyColumns();
  };
  new MutationObserver(() => {
    if (queued) return;
    queued = true;
    requestAnimationFrame(run);
  }).observe(document.body, { childList: true, subtree: true, characterData: true });
}
