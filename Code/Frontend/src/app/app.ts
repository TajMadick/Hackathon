import { HttpClient } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, interval, map, Observable, tap } from 'rxjs';
import { describeFault, requestError } from './error-messages';
import { BASE_PATH, HackathonService } from './swagger';

const actionErrorDurationMs = 12_000;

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
  private readonly actionError = signal<ReturnType<typeof requestError> | null>(null);
  private actionErrorTimer?: ReturnType<typeof setTimeout>;
  private readonly gridError = signal('');
  private readonly robotStatusError = signal('');
  private readonly sensorErrors = signal<string[]>([]);
  protected readonly resetting = signal(false);
  protected readonly selectionEnabled = signal(false);
  protected readonly selectedCell = signal<{ row: number; col: number } | null>(null);
  protected readonly movePending = signal(false);

  private readonly robotErrorRef = rxResource({
    stream: () => this.http.get<string[]>(`${this.apiRoot}/api/roboErrors`).pipe(
      map(faults => {
        if (!Array.isArray(faults) || !faults.every(fault => typeof fault === 'string')) {
          throw new Error('Der Server hat eine ungültige Liste von Sensorstörungen gesendet.');
        }
        return faults.map(describeFault);
      }),
      tap({
        next: faults => {
          this.sensorErrors.set(faults);
          this.robotStatusError.set('');
        },
        error: error => this.robotStatusError.set(requestError(error, 'Roboterstatus').message),
      }),
    ),
  });

  private readonly gridRef = rxResource<boolean[][], number>({
    params: signal(0),
    stream: () => this.service.apiGridGet().pipe(
      map((value: unknown) => {
        if (!isGrid(value)) throw new Error('Der Server hat ein ungültiges Spielfeld gesendet.');
        return value;
      }),
      tap({
        next: grid => {
          if (!this.resetting()) this.displayedGrid.set(grid);
          this.gridError.set('');
        },
        error: error => this.gridError.set(requestError(error, 'Spielfeld').message),
      }),
    ),
  });

  protected readonly errors = computed(() => {
    const action = this.actionError();
    const statusError = this.robotStatusError();
    const sensors = this.sensorErrors()
      .filter(fault => fault !== action?.detail)
      .map(fault => statusError ? `Zuletzt gemeldet: ${fault}` : fault);
    return [action?.message, this.gridError(), statusError, ...sensors].filter(Boolean);
  });

  protected readonly grid = this.displayedGrid;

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
    if (!this.hasThreeInARow()) {
      this.weWon.set(null);
    } else if (this.weWon() === null) {
      this.weWon.set(untracked(() => this.isMyTurn()));
    }
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.actionErrorTimer));
    interval(2000).pipe(takeUntilDestroyed()).subscribe(() => {
      if (!this.resetting() && !this.gridRef.isLoading()) this.gridRef.reload();
      if (!this.robotErrorRef.isLoading()) this.robotErrorRef.reload();
    });
  }

  private showActionError(error: unknown, operation: 'Spielzug' | 'Zurücksetzen'): void {
    clearTimeout(this.actionErrorTimer);
    this.actionError.set(requestError(error, operation));
    this.actionErrorTimer = setTimeout(() => this.actionError.set(null), actionErrorDurationMs);
  }

  private clearActionError(): void {
    clearTimeout(this.actionErrorTimer);
    this.actionError.set(null);
  }

  private submitMove(request: Observable<unknown>): void {
    this.movePending.set(true);
    request.pipe(finalize(() => this.movePending.set(false))).subscribe({
      next: () => {
        this.clearActionError();
        this.selectedCell.set(null);
        this.gridRef.reload();
      },
      error: error => this.showActionError(error, 'Spielzug'),
    });
  }

  onAction(): void {
    if (this.hasThreeInARow() || this.resetting() || this.movePending()) return;
    this.submitMove(this.service.apiMakeMoveGet());
  }

  onReset(): void {
    if (this.resetting() || this.movePending()) return;
    this.resetting.set(true);
    this.http.post<void>(`${this.apiRoot}/api/grid/reset`, null).subscribe({
      next: () => {
        this.displayedGrid.set(emptyGrid);
        this.selectedCell.set(null);
        this.clearActionError();
        this.resetting.set(false);
        this.gridRef.reload();
        this.isMyTurn.set(true);
        this.weWon.set(null);
      },
      error: error => {
        this.showActionError(error, 'Zurücksetzen');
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
    if (!this.selectionEnabled() || this.resetting() || this.movePending()) return;
    this.selectedCell.set({ row, col });
  }

  onConfirmSelection(): void {
    const cell = this.selectedCell();
    if (!this.selectionEnabled() || !cell || this.resetting() || this.movePending()) return;

    if (this.hasThreeInARow() || this.grid()[cell.row][cell.col]) return;
    this.submitMove(this.service.apiMakeCustomMoveGet(cell.row, cell.col));
  }
}
