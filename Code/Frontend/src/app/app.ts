import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval, map, switchMap, timer } from 'rxjs';
import { HackathonService } from './swagger';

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
  private readonly lastGrid = signal<boolean[][]>(emptyGrid);
  private readonly moveError = signal('');

  protected readonly gridRef = rxResource<boolean[][], number>({
    params: signal(0),
    stream: () => this.service.apiGridGet().pipe(map((value: unknown) => {
      if (!isGrid(value)) throw new Error('Backend returned an invalid 3×3 grid.');
      this.lastGrid.set(value);
      this.moveError.set('');
      return value;
    })),
  });

  protected readonly grid = computed(() => this.gridRef.hasValue() ? this.gridRef.value() : this.lastGrid());
  protected readonly statusErrorGrid = computed(() => this.moveError() || errorMessage(this.gridRef.error()));

  constructor() {
    interval(3000).pipe(takeUntilDestroyed()).subscribe(() => this.gridRef.reload());
  }

  onAction(): void {
    this.service.apiMakeMoveGet().pipe(
      switchMap(() => timer(2000))
    ).subscribe({
      next: () => this.gridRef.reload(),
      error: error => this.moveError.set(errorMessage(error)),
    });
  }
}
