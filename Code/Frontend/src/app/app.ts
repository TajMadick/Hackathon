import { Component, computed, inject, signal,  } from '@angular/core';
import { HackathonService } from './swagger';
import { rxResource,  } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { switchMap, timer } from 'rxjs';

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  
  protected service = inject(HackathonService);

  protected grid = computed<boolean[][] | undefined>(() => this.gridRef.hasValue() ? this.gridRef.value() : undefined);
  protected gridRef = rxResource({
    params: signal(0),
    stream: () => this.service.apiGridGet()
  })

  protected statusErrorGrid = computed(() => {
    const error = this.gridRef.error();
    if (!(error instanceof HttpErrorResponse)) return error ? 'Unknown error at backend call.' : '';
    console.log(JSON.stringify(error, null, 2));
    let errorDetail = 'An error occured when calling the backend';
    if (error.error) {
      errorDetail = typeof error.error === 'string'
        ? error.error : JSON.stringify(error.error);
    }
    return `${error.message || `HTTP ${error.status}`}.\r\n${errorDetail}`;
  });

  onAction(): void {
    this.service.apiMakeMoveGet().pipe(
      switchMap(() => timer(2000))
    ).subscribe(() => this.gridRef.reload());
  }
}
