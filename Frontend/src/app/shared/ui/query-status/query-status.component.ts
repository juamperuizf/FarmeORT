import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-query-status',
  imports: [MatButtonModule, MatProgressSpinnerModule],
  templateUrl: './query-status.component.html',
  styleUrl: './query-status.component.css',
})
export class QueryStatusComponent {
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly emptyMessage = input('Todavía no hay resultados.');
  readonly retry = output<void>();
}
