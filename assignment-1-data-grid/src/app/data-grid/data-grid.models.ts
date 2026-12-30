export type SortDirection = 'asc' | 'desc';

export interface GridColumn<T extends object> {
  key: keyof T & string;
  header: string;
  sortable?: boolean;
  formatter?: (value: T[keyof T], row: T) => string;
}

export interface SortState<T extends object> {
  column: (keyof T & string) | null;
  direction: SortDirection;
}

export interface DocumentRow {
  id: number;
  fileName: string;
  pages: number;
  status: 'Queued' | 'Processing' | 'Indexed' | 'Error';
}

export interface BatchRow {
  batchCode: string;
  scanner: string;
  itemCount: number;
  createdAt: string;
}

export interface UserRow {
  userId: string;
  fullName: string;
  role: 'Operator' | 'Reviewer' | 'Admin';
  active: boolean;
}
