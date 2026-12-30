import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { BatchRow } from '../data-grid/data-grid.models';
import { DocumentApiDto } from './document-api.service';
import { AppConfigService } from './app-config.service';

@Injectable({ providedIn: 'root' })
export class BatchApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfigService);

  private readonly _batches = signal<readonly BatchRow[]>([]);
  private readonly _error = signal<string | null>(null);

  readonly batches = this._batches.asReadonly();
  readonly error = this._error.asReadonly();
  private get baseUrl(): string {
    return `${this.config.apiBaseUrl}/batches`;
  }
  load(): void {
    this._error.set(null);
    this.http.get<BatchRow[]>(this.baseUrl).subscribe({
      next: (items) => this._batches.set(items),
      error: () => this._error.set('Could not load batches from API.'),
    });
  }

  create(batch: Omit<BatchRow, 'createdAt'>): void {
    this._error.set(null);
    this.http.post<BatchRow>(this.baseUrl, batch).subscribe({
      next: (created) => this._batches.update((rows) => [...rows, created]),
      error: (err) =>
        this._error.set(
          typeof err?.error === 'string' ? err.error : 'Could not create batch.'
        ),
    });
  }

  ingest(batchCode: string, onIngested?: () => void): void {
    this._error.set(null);
    this.http
      .post<DocumentApiDto[]>(`${this.baseUrl}/${encodeURIComponent(batchCode)}/ingest`, {})
      .subscribe({
        next: () => onIngested?.(),
        error: () => this._error.set(`Could not ingest batch ${batchCode}.`),
      });
  }

  remove(batchCode: string): void {
    this._error.set(null);
    this.http.delete(`${this.baseUrl}/${encodeURIComponent(batchCode)}`).subscribe({
      next: () =>
        this._batches.update((rows) =>
          rows.filter((row) => row.batchCode !== batchCode)
        ),
      error: () => this._error.set('Could not delete batch.'),
    });
  }
}
