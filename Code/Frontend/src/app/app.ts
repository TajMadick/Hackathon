import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, OnInit, OnDestroy, NgZone, signal, untracked } from '@angular/core';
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
export class App implements OnInit, OnDestroy {
  private readonly service = inject(HackathonService);
  private readonly http = inject(HttpClient);
  private readonly apiRoot = inject(BASE_PATH);
  private readonly displayedGrid = signal<boolean[][]>(emptyGrid);
  private lastObservedBlockCount = 0;
  protected readonly moveError = signal('');
  protected readonly resetting = signal(false);
  protected readonly selectionEnabled = signal(false);
  protected readonly selectedCell = signal<{ row: number; col: number } | null>(null);
  protected readonly customMovePending = signal(false);

  // für Stream
  private zone = inject(NgZone);
  private eventSource?: EventSource;
  private readonly robotErrorLastSeen = new Map<string, number>();
  protected readonly robotErrors = signal<string[]>([]);

  ngOnInit() {
    this.eventSource = new EventSource(`${this.apiRoot}/api/roboErrors/stream`);

    this.eventSource.addEventListener('backend-error', (event: MessageEvent) => {
      const data = JSON.parse(event.data);
      const message = data.fehler ?? data.Fehler;
      if (typeof message !== 'string' || !message) return;
      this.zone.run(() => {
        this.robotErrorLastSeen.set(message, Date.now());
        this.robotErrors.set([...this.robotErrorLastSeen.keys()]);
      });
    });
  }

  ngOnDestroy() {
    this.eventSource?.close();
  }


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
  protected readonly gridError = computed(() => errorMessage(this.gridRef.error()));

  protected readonly isMyTurn = signal(true);
  protected readonly hasThreeInARow = computed(() => {
    for (let i = 0; i < 3; i++) {
      if (this.grid()[i][0] && this.grid()[i][1] && this.grid()[i][2]) return true;
      if (this.grid()[0][i] && this.grid()[1][i] && this.grid()[2][i]) return true;
    }
    return (this.grid()[0][0] && this.grid()[1][1] && this.grid()[2][2])
      || (this.grid()[0][2] && this.grid()[1][1] && this.grid()[2][0]);
  });

  toggleTurn(): void {
    if (this.weWon() !== null) return;
    this.isMyTurn.update(turn => !turn);
  }

  protected readonly weWon = signal<boolean | null>(null);

  private readonly winnerEffect = effect(() => {
    if (this.hasThreeInARow() && this.weWon() === null) {
      this.weWon.set(untracked(() => this.isMyTurn()));
    }
  });

  constructor() {
    interval(2000).pipe(takeUntilDestroyed()).subscribe(() => {
      if (!this.resetting()) this.gridRef.reload();
      const cutoff = Date.now() - 3500;
      let changed = false;
      for (const [message, lastSeen] of this.robotErrorLastSeen) {
        if (lastSeen < cutoff) {
          this.robotErrorLastSeen.delete(message);
          changed = true;
        }
      }
      if (changed) this.robotErrors.set([...this.robotErrorLastSeen.keys()]);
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
    if (this.hasThreeInARow() || this.resetting() || this.customMovePending()) return;
    this.service.apiMakeMoveGet().pipe(
      switchMap(() => timer(2000))
    ).subscribe({
      next: () => this.gridRef.reload(),
      error: error => this.moveError.set(errorMessage(error)),
    });
  }

  onReset(): void {
    if (this.resetting() || this.customMovePending()) return;
    this.resetting.set(true);
    this.http.post<void>(`${this.apiRoot}/api/grid/reset`, null).subscribe({
      next: () => {
        this.displayedGrid.set(emptyGrid);
        this.lastObservedBlockCount = 0;
        this.selectedCell.set(null);
        this.moveError.set('');
        this.resetting.set(false);
        this.gridRef.reload();
        this.isMyTurn.set(true);
        this.weWon.set(null);
      },
      error: error => {
        this.moveError.set(errorMessage(error));
        this.resetting.set(false);
      },
    });
  }

  onToggleSelection(): void {
    const enabled = !this.selectionEnabled();
    this.selectionEnabled.set(enabled);
    if (!enabled) this.selectedCell.set(null);
  }

  onSelectCell(row: number, col: number): void {
    if (!this.selectionEnabled() || this.resetting() || this.customMovePending()) return;
    this.selectedCell.set({ row, col });
  }

  onConfirmSelection(): void {
    const cell = this.selectedCell();
    if (!this.selectionEnabled() || !cell || this.resetting() || this.customMovePending()) return;

    this.customMovePending.set(true);
    this.service.apiMakeCustomMoveGet(cell.row, cell.col).pipe(
      switchMap(() => timer(2000))
    ).subscribe({
      next: () => {
        this.selectedCell.set(null);
        this.moveError.set('');
        this.customMovePending.set(false);
        this.gridRef.reload();
      },
      error: error => {
        this.moveError.set(errorMessage(error));
        this.customMovePending.set(false);
      },
    });
  }
}
