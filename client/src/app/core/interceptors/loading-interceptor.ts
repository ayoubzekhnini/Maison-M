import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { finalize } from 'rxjs';
import { SKIP_LOADING } from '../contexts/skip-loading';
import { BusyService } from '../services/busy-service';

export const loadingInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.context.get(SKIP_LOADING)) return next(req);

  const busyService = inject(BusyService);
  busyService.busy();

  return next(req).pipe(finalize(() => busyService.idle()));
};
