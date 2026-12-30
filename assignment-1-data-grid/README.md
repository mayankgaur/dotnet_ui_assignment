# Challenge 1 — Angular Reusable Data Grid

Generic Angular 19 standalone grid (`<app-data-grid>`) rendering Documents, Batches, and Users with no third-party grid libraries.

## Prerequisites

- Node.js 20 LTS or newer
- Angular CLI 19 (`npm install -g @angular/cli@19`)

## Run

```bash
npm install
npx ng serve
```

To stream live document statuses into the Documents tab, start `doc-queue-api` on `http://localhost:5000` before opening `http://localhost:4200`.

## Design notes

- `DataGridStateService<T>` owns `filterText`, `sort`, and `selectedRow` via Angular Signals and exposes `visibleRows` as a `computed()` projection.
- Providing `DataGridStateService` at the host component level scopes state per screen/tab instead of sharing a root singleton.
- `DataGridComponent<T>` uses `ChangeDetectionStrategy.OnPush`, signal `input()` / `output()` APIs, and strict `keyof T & string` column typing so misspelled column keys fail at compile time.
- Sorting uses numeric-aware `localeCompare` for strings and direct subtraction for numbers and booleans, keeping `null`/`undefined` values grouped consistently.
- Keyboard selection works with `Enter` and `Space`, and column headers expose `aria-sort`.
