import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval, map, switchMap, timer } from 'rxjs';
import { BASE_PATH, HackathonService } from './swagger';

const emptyGrid: boolean[][] = [
  [false, false, false],
  [false, false, false],
  [false, false, false],
];

function isGrid(value: unknown): value is boolean[][] {
  return Array.isArray(value) && value.length === 3 && value.every(
    row => Array.isArray(row) && row.length === 3 && row.every(cell => typeof cell === 'boolean')
  );
}

function errorMessage(error: unknown): string {
  if (!error) return '';
  if (!(error instanceof HttpErrorResponse)) {
    return error instanceof Error ? error.message : 'Unknown backend error.';
  }

  const detail = error.error?.detail ?? error.error?.Fehler;
  return detail ? `HTTP ${error.status}: ${detail}` : error.message;
}

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  private readonly service = inject(HackathonService);
  private readonly http = inject(HttpClient);
  private readonly apiRoot = inject(BASE_PATH);
  private readonly displayedGrid = signal<boolean[][]>(emptyGrid);
  private lastObservedBlockCount = 0;
  private readonly moveError = signal('');
  protected readonly resetting = signal(false);

  protected readonly gridRef = rxResource<boolean[][], number>({
    params: signal(0),
    stream: () => this.service.apiGridGet().pipe(map((value: unknown) => {
      if (!isGrid(value)) throw new Error('Backend returned an invalid 3×3 grid.');
      if (this.resetting()) return value;
      const blockCount = this.getBlockCount(value);
      if (blockCount > this.lastObservedBlockCount) {
        this.displayedGrid.set(value);
      }
      this.lastObservedBlockCount = blockCount;
      this.moveError.set('');
      return value;
    })),
  });

  protected readonly grid = this.displayedGrid;
  protected readonly statusErrorGrid = computed(() => this.moveError() || errorMessage(this.gridRef.error()));

  constructor() {
    interval(2000).pipe(takeUntilDestroyed()).subscribe(() => {
      if (!this.resetting()) this.gridRef.reload();
    });
  }

  getBlockCount(grid: boolean[][]): number {
    let cnt = 0;
    for (const row of grid) {
      for (const cell of row){
        if (cell) cnt++;
      }
    }

    return cnt;
  }

  onAction(): void {
    if (this.resetting()) return;
    this.service.apiMakeMoveGet().pipe(
      switchMap(() => timer(2000))
    ).subscribe({
      next: () => this.gridRef.reload(),
      error: error => this.moveError.set(errorMessage(error)),
    });
  }

  onReset(): void {
    if (this.resetting()) return;
    this.resetting.set(true);
    this.http.post<void>(`${this.apiRoot}/api/grid/reset`, null).subscribe({
      next: () => {
        this.displayedGrid.set(emptyGrid);
        this.lastObservedBlockCount = 0;
        this.moveError.set('');
        this.resetting.set(false);
        this.gridRef.reload();
      },
      error: error => {
        this.moveError.set(errorMessage(error));
        this.resetting.set(false);
      },
    });
  }
}
