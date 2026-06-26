import { useCallback, useState } from 'react';
import type { z } from 'zod';

export function useZodForm<T extends Record<string, unknown>>(schema: z.ZodType<T>, initial: T) {
  const [values, setValues] = useState<T>(initial);
  const [errors, setErrors] = useState<Partial<Record<keyof T, string>>>({});
  const [submitted, setSubmitted] = useState(false);

  const setField = useCallback(<K extends keyof T>(key: K, value: T[K]) => {
    setValues((current) => ({ ...current, [key]: value }));
    setErrors((current) => {
      const next = { ...current };
      delete next[key];
      return next;
    });
  }, []);

  const validate = useCallback((): boolean => {
    const result = schema.safeParse(values);
    if (result.success) {
      setErrors({});
      return true;
    }

    const fieldErrors: Partial<Record<keyof T, string>> = {};
    for (const issue of result.error.issues) {
      const key = issue.path[0] as keyof T;
      if (key && !fieldErrors[key]) {
        fieldErrors[key] = issue.message;
      }
    }
    setErrors(fieldErrors);
    return false;
  }, [schema, values]);

  const reset = useCallback((next?: T) => {
    setValues(next ?? initial);
    setErrors({});
    setSubmitted(false);
  }, [initial]);

  const fieldError = (key: keyof T) => (submitted ? errors[key] : undefined);
  const hasError = (key: keyof T) => submitted && Boolean(errors[key]);

  return {
    values,
    setValues,
    setField,
    errors,
    submitted,
    setSubmitted,
    validate,
    reset,
    fieldError,
    hasError,
  };
}
