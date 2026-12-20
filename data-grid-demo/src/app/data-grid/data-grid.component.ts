import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
} from '@angular/core';
import { GridColumn } from './data-grid.models';
import { DataGridStateService } from './data-grid.state';

@Component({
  selector: 'app-data-grid',
  standalone: true,
  templateUrl: './data-grid.component.html',
  styleUrl: './data-grid.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DataGridComponent<T extends object> {
  protected readonly state = inject<DataGridStateService<T>>(
    DataGridStateService
  );

  readonly columns = input.required<readonly GridColumn<T>[]>();
  readonly data = input<readonly T[]>([]);
  readonly emptyMessage = input<string>('No records found.');
  readonly rowKey = input<(keyof T & string) | undefined>(undefined);

  readonly rowSelected = output<T>();

  constructor() {
    effect(() => {
      this.state.setRows(this.data());
    });
  }

  protected onHeaderClick(col: GridColumn<T>): void {
    if (col.sortable === false) {
      return;
    }
    this.state.toggleSort(col.key);
  }

  protected onRowClick(row: T): void {
    this.state.selectRow(row);
    this.rowSelected.emit(row);
  }

  protected isSelected(row: T): boolean {
    const selected = this.state.selectedRow();
    if (!selected) return false;
    const key = this.rowKey();
    return key ? selected[key] === row[key] : selected === row;
  }

  protected trackRow(index: number, row: T): unknown {
    const key = this.rowKey();
    return key ? row[key] : index;
  }

  protected formatCell(row: T, col: GridColumn<T>): string {
    const value = row[col.key];
    return col.formatter ? col.formatter(value, row) : String(value ?? '');
  }

  protected sortIndicator(col: GridColumn<T>): string {
    const current = this.state.sort();
    if (current.column !== col.key) return '';
    return current.direction === 'asc' ? '▲' : '▼';
  }
}
