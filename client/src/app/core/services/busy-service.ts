import { computed, Injectable, signal } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class BusyService {
  busyCount = signal<number>(0);
  isLoading = computed(() => this.busyCount() > 0)
  busy() {
    this.busyCount.update(c => c + 1);
  }

  idle() {
    this.busyCount.update(c => Math.max(0, c - 1));

  }
}
