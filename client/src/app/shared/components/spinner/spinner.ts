import { Component, inject } from '@angular/core';
import { BusyService } from '../../../core/services/busy-service';
import { MatSpinner } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-spinner',
  imports: [MatSpinner],
  templateUrl: './spinner.html',
  styleUrl: './spinner.scss',
})
export class Spinner {
  busyService = inject(BusyService);
}
