import { environment } from '../../../environments/environment';

interface RuntimeConfig {
  apiUrl?: unknown;
}

/**
 * Reads `/config.json` before Angular starts, so the address of the API can be changed on the
 * published site by editing that file, without compiling again. When the file is missing or does
 * not hold a valid `apiUrl`, the address compiled in the environment is kept.
 */
export async function applyRuntimeConfig(): Promise<void> {
  try {
    const response = await fetch('/config.json', { cache: 'no-store' });
    if (!response.ok) {
      return;
    }

    const config = (await response.json()) as RuntimeConfig;
    if (typeof config.apiUrl === 'string' && config.apiUrl.trim()) {
      environment.apiUrl = config.apiUrl.trim().replace(/\/+$/, '');
    }
  } catch (error) {
    console.warn('/config.json could not be read; the compiled API address is used.', error);
  }
}
