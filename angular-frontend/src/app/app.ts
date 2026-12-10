import { Component } from '@angular/core';

@Component({
  selector: 'app-root',
  imports: [],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  /** 3×3-Anzeigedaten; kann später direkt mit der Backend-Antwort befüllt werden. */
  grid: boolean[][] = [
    [false, true, false],
    [false, false, false],
    [false, false, false]
  ];

  errorMessage: string | null = null;

  spielzugGestartet(): void {
    console.log('Spielzug gestartet');
  }
}
