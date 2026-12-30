import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { DataGridComponent } from '../data-grid/data-grid.component';
import {
  BatchRow,
  DocumentRow,
  GridColumn,
  UserRow,
} from '../data-grid/data-grid.models';
import { DataGridStateService } from '../data-grid/data-grid.state';
import { BatchApiService } from '../services/batch-api.service';
import { DocumentApiService } from '../services/document-api.service';
import { UserApiService } from '../services/user-api.service';

type DatasetTab = 'documents' | 'batches' | 'users';

@Component({
  selector: 'app-capture-workspace',
  standalone: true,
  imports: [DataGridComponent],
  providers: [DataGridStateService],
  templateUrl: './capture-workspace.component.html',
  styleUrl: './capture-workspace.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaptureWorkspaceComponent implements OnInit {
  protected readonly gridState = inject(DataGridStateService);
  protected readonly documentApi = inject(DocumentApiService);
  protected readonly batchApi = inject(BatchApiService);
  protected readonly userApi = inject(UserApiService);
  protected readonly activeTab = signal<DatasetTab>('documents');

  private uploadCounter = 1;
  private batchCounter = 403;
  private userCounter = 4;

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

  ngOnInit(): void {
    this.documentApi.load();
    this.documentApi.connectEvents();
    this.batchApi.load();
    this.userApi.load();
  }

  protected switchTab(tab: DatasetTab): void {
    this.activeTab.set(tab);
    this.gridState.selectRow(null);
    this.gridState.setFilter('');
    this.gridState.resetSort();
  }

  protected onFilter(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.gridState.setFilter(value);
  }

  protected submitSampleScan(): void {
    const seq = this.uploadCounter++;
    this.documentApi.submit(`scan-${seq}.pdf`, (seq % 8) + 1);
  }

  protected deleteSelectedDocument(): void {
    const selected = this.gridState.selectedRow() as DocumentRow | null;
    if (!selected || this.activeTab() !== 'documents') {
      return;
    }
    this.documentApi.remove(selected.id);
    this.gridState.selectRow(null);
  }

  protected addSampleBatch(): void {
    const code = `B-${this.batchCounter++}`;
    this.batchApi.create({
      batchCode: code,
      scanner: 'Mailroom-02',
      itemCount: 4,
    });
  }

  protected ingestSelectedBatch(): void {
    const selected = this.gridState.selectedRow() as BatchRow | null;
    if (!selected || this.activeTab() !== 'batches') {
      return;
    }
    this.batchApi.ingest(selected.batchCode, () => {
      this.switchTab('documents');
    });
  }

  protected deleteSelectedBatch(): void {
    const selected = this.gridState.selectedRow() as BatchRow | null;
    if (!selected || this.activeTab() !== 'batches') {
      return;
    }
    this.batchApi.remove(selected.batchCode);
    this.gridState.selectRow(null);
  }

  protected addSampleUser(): void {
    const num = String(this.userCounter++).padStart(2, '0');
    this.userApi.create({
      userId: `u-${num}`,
      fullName: `Operator ${num}`,
      role: 'Operator',
      active: true,
    });
  }

  protected toggleSelectedUserActive(): void {
    const selected = this.gridState.selectedRow() as UserRow | null;
    if (!selected || this.activeTab() !== 'users') {
      return;
    }
    const updated: UserRow = { ...selected, active: !selected.active };
    this.userApi.update(selected.userId, {
      fullName: updated.fullName,
      role: updated.role,
      active: updated.active,
    });
    this.gridState.selectRow(updated);
  }

  protected deleteSelectedUser(): void {
    const selected = this.gridState.selectedRow() as UserRow | null;
    if (!selected || this.activeTab() !== 'users') {
      return;
    }
    this.userApi.remove(selected.userId);
    this.gridState.selectRow(null);
  }

  protected onRowSelected(_row: DocumentRow | BatchRow | UserRow): void {}
}
