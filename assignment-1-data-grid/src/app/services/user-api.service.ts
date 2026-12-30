import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { UserRow } from '../data-grid/data-grid.models';
import { AppConfigService } from './app-config.service';

@Injectable({ providedIn: 'root' })
export class UserApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfigService);

  private readonly _users = signal<readonly UserRow[]>([]);
  private readonly _error = signal<string | null>(null);

  readonly users = this._users.asReadonly();
  readonly error = this._error.asReadonly();
  private get baseUrl(): string {
    return `${this.config.apiBaseUrl}/users`;
  }

  load(): void {
    this._error.set(null);
    this.http.get<UserRow[]>(this.baseUrl).subscribe({
      next: (items) => this._users.set(items),
      error: () => this._error.set('Could not load users from API.'),
    });
  }

  create(user: UserRow): void {
    this._error.set(null);
    this.http.post<UserRow>(this.baseUrl, user).subscribe({
      next: (created) => this._users.update((rows) => [...rows, created]),
      error: (err) =>
        this._error.set(
          typeof err?.error === 'string' ? err.error : 'Could not create user.'
        ),
    });
  }

  update(userId: string, patch: Omit<UserRow, 'userId'>): void {
    this._error.set(null);
    this.http.put<UserRow>(`${this.baseUrl}/${encodeURIComponent(userId)}`, patch).subscribe({
      next: (updated) =>
        this._users.update((rows) =>
          rows.map((row) => (row.userId === updated.userId ? updated : row))
        ),
      error: () => this._error.set('Could not update user.'),
    });
  }

  remove(userId: string): void {
    this._error.set(null);
    this.http.delete(`${this.baseUrl}/${encodeURIComponent(userId)}`).subscribe({
      next: () =>
        this._users.update((rows) => rows.filter((row) => row.userId !== userId)),
      error: () => this._error.set('Could not delete user.'),
    });
  }
}
