import { useState, useCallback } from 'react';

interface UseApiCallOptions<T> {
  onSuccess?: (data: T) => void;
  onError?: (error: Error) => void;
}

/**
 * Custom hook for handling API calls with loading and error states
 * Provides a consistent pattern for async operations
 */
export const useApiCall = <T = any>() => {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string>('');

  const execute = useCallback(
    async (
      apiCall: () => Promise<T>,
      options?: UseApiCallOptions<T>
    ): Promise<T | undefined> => {
      setLoading(true);
      setError('');

      try {
        const result = await apiCall();
        options?.onSuccess?.(result);
        return result;
      } catch (err: any) {
        const errorMessage = err.message || 'Si è verificato un errore';
        setError(errorMessage);
        options?.onError?.(err);
        return undefined;
      } finally {
        setLoading(false);
      }
    },
    []
  );

  const clearError = useCallback(() => {
    setError('');
  }, []);

  return {
    loading,
    error,
    execute,
    clearError,
    setError,
  };
};
