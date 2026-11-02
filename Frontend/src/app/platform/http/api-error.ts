import { HttpErrorResponse } from '@angular/common/http';

export function apiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Ocurrió un error inesperado. Intentá nuevamente.';
  }

  if (error.status === 0) {
    return 'No pudimos conectar con el servidor. Verificá la conexión e intentá nuevamente.';
  }

  if (error.status >= 500) {
    return 'El servidor no pudo completar la consulta. Intentá nuevamente en unos momentos.';
  }

  const errors: unknown = error.error?.errors;
  if (Array.isArray(errors)) {
    const messages = errors.filter((message): message is string => typeof message === 'string');
    if (messages.length) {
      return messages.join(' ');
    }
  }

  if (errors && typeof errors === 'object') {
    const messages = Object.values(errors)
      .flat()
      .filter((message): message is string => typeof message === 'string');
    if (messages.length) {
      return messages.join(' ');
    }
  }

  return 'No se pudo completar la consulta. Revisá los filtros e intentá nuevamente.';
}
