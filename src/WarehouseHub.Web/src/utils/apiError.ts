import axios from 'axios';

type ApiErrorBody = {
  message?: string;
  errors?: string[];
};

export function getApiErrorMessage(error: unknown, fallback = 'Request failed'): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as ApiErrorBody | undefined;
    if (data?.errors?.length) {
      return data.errors.join(' ');
    }
    return data?.message ?? error.message ?? fallback;
  }
  return error instanceof Error ? error.message : fallback;
}

export function getApiValidationErrors(error: unknown): string[] {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as ApiErrorBody | undefined;
    if (data?.errors?.length) {
      return data.errors;
    }
  }
  return [];
}
