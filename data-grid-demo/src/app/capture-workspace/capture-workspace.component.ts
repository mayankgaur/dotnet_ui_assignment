import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { DataGridComponent } from '../data-grid/data-grid.component';
import {
  BatchRow,
  DocumentRow,
  GridColumn,
  UserRow,
} from '../data-grid/data-grid.models';
import { DataGridStateService } from '../data-grid/data-grid.state';

type DatasetTab = 'documents' | 'batches' | 'users';

@Component({
  selector: 'app-capture-workspace',
  standalone: true,
  imports: [DataGridComponent],
  providers: [DataGridStateService],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <button type="button" (click)="switchTab('documents')">Documents</button>
      <button type="button" (click)="switchTab('batches')">Batches</button>
      <button type="button" (click)="switchTab('users')">Users</button>
      <input
        type="search"
        placeholder="Filter rows..."
        [value]="gridState.filterText()"
        (input)="onFilter($event)"
      />
    </div>

    @switch (activeTab()) {
      @case ('documents') {
        <app-data-grid
          [columns]="documentColumns"
          [data]="documents"
          rowKey="id"
          (rowSelected)="onRowSelected($event)"
        />
      }
      @case ('batches') {
        <app-data-grid
          [columns]="batchColumns"
          [data]="batches"
          rowKey="batchCode"
          (rowSelected)="onRowSelected($event)"
        />
      }
      @case ('users') {
        <app-data-grid
          [columns]="userColumns"
          [data]="users"
          rowKey="userId"
          (rowSelected)="onRowSelected($event)"
        />
      }
    }
  `,
})
export class CaptureWorkspaceComponent {
  protected readonly gridState = inject(DataGridStateService);
  protected readonly activeTab = signal<DatasetTab>('documents');

  readonly documentColumns: readonly GridColumn<DocumentRow>[] = [
    { key: 'id', header: 'ID' },
    { key: 'fileName', header: 'File Name' },
    { key: 'pages', header: 'Pages' },
    { key: 'status', header: 'Status' },
  ];

  readonly batchColumns: readonly GridColumn<BatchRow>[] = [
    { key: 'batchCode', header: 'Batch' },
    { key: 'scanner', header: 'Scanner' },
    { key: 'itemCount', header: 'Items' },
    { key: 'createdAt', header: 'Created' },
  ];

  readonly userColumns: readonly GridColumn<UserRow>[] = [
    { key: 'userId', header: 'User ID' },
    { key: 'fullName', header: 'Name' },
    { key: 'role', header: 'Role' },
    {
      key: 'active',
      header: 'Status',
      formatter: (v) => (v ? 'Active' : 'Disabled'),
    },
  ];

  readonly documents: readonly DocumentRow[] = [
    { id: 101, fileName: 'inv-2026-001.pdf', pages: 4, status: 'Indexed' },
    { id: 102, fileName: 'po-8842.tiff', pages: 12, status: 'Queued' },
    { id: 103, fileName: 'claim-scan.pdf', pages: 2, status: 'Error' },
  ];

  readonly batches: readonly BatchRow[] = [
    { batchCode: 'B-401', scanner: 'Mailroom-01', itemCount: 38, createdAt: '2026-12-20' },
    { batchCode: 'B-402', scanner: 'AP-Desk-03', itemCount: 15, createdAt: '2026-12-20' },
  ];

  readonly users: readonly UserRow[] = [
    { userId: 'u-01', fullName: 'A. Kulkarni', role: 'Operator', active: true },
    { userId: 'u-02', fullName: 'R. Nair', role: 'Reviewer', active: false },
  ];

  protected switchTab(tab: DatasetTab): void {
    this.activeTab.set(tab);
    this.gridState.selectRow(null);
    this.gridState.setFilter('');
  }

  protected onFilter(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.gridState.setFilter(value);
  }

  protected onRowSelected(row: DocumentRow | BatchRow | UserRow): void {
    console.debug('selected row', row);
  }
}