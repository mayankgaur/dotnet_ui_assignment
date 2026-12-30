import { HttpClient } from '@angular/common/http';
import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { DocumentRow } from '../data-grid/data-grid.models';
import { AppConfigService } from './app-config.service';

export interface DocumentApiDto extends DocumentRow {
  updatedAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class DocumentApiService {
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);
  private readonly config = inject(AppConfigService);

  private readonly _documents = signal<readonly DocumentRow[]>([]);
  private readonly _error = signal<string | null>(null);
  private eventSource: EventSource | null = null;

  readonly documents = this._documents.asReadonly();
  readonly error = this._error.asReadonly();

  private get baseUrl(): string {
    return `${this.config.apiBaseUrl}/documents`;
  }

  constructor() {
    this.destroyRef.onDestroy(() => this.eventSource?.close());
  }

  load(): void {
    this._error.set(null);
    this.http.get<DocumentApiDto[]>(this.baseUrl).subscribe({
      next: (items) => this._documents.set(items),
      error: () => this._error.set('Could not load documents from API.'),
    });
  }

  connectEvents(): void {
    if (this.eventSource) {
      return;
    }

    this.eventSource = new EventSource(`${this.baseUrl}/events`);
    this.eventSource.onmessage = (event) => {
      const incoming = JSON.parse(event.data) as DocumentApiDto;
      this.upsertRow(incoming);
    };
    this.eventSource.onerror = () => {
      this._error.set('Live status stream disconnected.');
    };
  }

  submit(fileName: string, pages: number): void {
    this._error.set(null);
    this.http
      .post<DocumentApiDto>(this.baseUrl, { fileName, pages })
      .subscribe({
        next: (created) => this.upsertRow(created),
        error: () => this._error.set('Document submission failed.'),
      });
  }

  remove(id: number): void {
    this._error.set(null);
    this.http.delete(`${this.baseUrl}/${id}`).subscribe({
      next: () =>
        this._documents.update((rows) => rows.filter((row) => row.id !== id)),
      error: () => this._error.set('Could not delete document.'),
    });
  }

  private upsertRow(next: DocumentApiDto): void {
    const row: DocumentRow = {
      id: next.id,
      fileName: next.fileName,
      pages: next.pages,
      status: next.status,
    };

    this._documents.update((rows) => {
      const idx = rows.findIndex((item) => item.id === row.id);
      if (idx === -1) {
        return [...rows, row];
      }
      const copy = [...rows];
      copy[idx] = row;
      return copy;
    });
  }
}
