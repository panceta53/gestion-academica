import { HttpInterceptorFn } from '@angular/common/http';

/** The API rejects writes without this header, which a cross-site form cannot send. */
export const csrfInterceptor: HttpInterceptorFn = (request, next) =>
  next(request.clone({ setHeaders: { 'X-Requested-With': 'XMLHttpRequest' } }));
