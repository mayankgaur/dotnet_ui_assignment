import { Injectable, computed, signal } from '@angular/core';
import { SortDirection, SortState } from './data-grid.models';

@Injectable()
export class DataGridStateService<T extends object> {
  private readonly _rows = signal<readonly T[]>([]);
  private readonly _filterText = signal<string>('');
  private readonly _sort = signal<SortState<T>>({
    column: null,
    direction: 'asc',
  });
  private readonly _selectedRow = signal<T | null>(null);

  readonly filterText = this._filterText.asReadonly();
  readonly sort = this._sort.asReadonly();
  readonly selectedRow = this._selectedRow.asReadonly();

  readonly visibleRows = computed<readonly T[]>(() => {
    const query = this._filterText().trim().toLowerCase();
    const { column, direction } = this._sort();

    const filtered = query
      ? this._rows().filter((row) =>
          Object.values(row).some((val) =>
            String(val ?? '')
              .toLowerCase()
              .includes(query)
          )
        )
      : [...this._rows()];

    if (!column) {
      return filtered;
    }

    const factor = direction === 'asc' ? 1 : -1;
    return filtered.sort((a, b) => compareValues(a[column], b[column]) * factor);
  });

  setRows(rows: readonly T[]): void {
    this._rows.set(rows);
  }

  setFilter(text: string): void {
    this._filterText.set(text);
  }

  toggleSort(column: keyof T & string): void {
    const current = this._sort();
    if (current.column === column) {
      const next: SortDirection = current.direction === 'asc' ? 'desc' : 'asc';
      this._sort.set({ column, direction: next });
      return;
    }
    this._sort.set({ column, direction: 'asc' });
  }

  resetSort(): void {
    this._sort.set({ column: null, direction: 'asc' });
  }

  selectRow(row: T | null): void {
    this._selectedRow.set(row);
  }
}

function compareValues(a: unknown, b: unknown): number {
  if (a === b) return 0;
  if (a == null) return -1;
  if (b == null) return 1;
  if (typeof a === 'number' && typeof b === 'number') {
    return a - b;
  }
  if (typeof a === 'boolean' && typeof b === 'boolean') {
    return Number(a) - Number(b);
  }
  return String(a).localeCompare(String(b), undefined, { numeric: true });
}
