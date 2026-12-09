import { Component } from '@angular/core';

@Component({
  selector: 'app-root',
  imports: [],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  // Platzhalter für die später vom Backend gelieferte 3x3-Matrix.
  grid: boolean[][] = [
    [true, false, false],
    [false, false, true],
    [true, false, true]
  ];
  errorMessage: string | null = null;

  get activeCount(): number {
    return this.grid.flat().filter(Boolean).length;
  }

  spielzugGestartet(): void {
    console.log('Spielzug gestartet');
  }
}
