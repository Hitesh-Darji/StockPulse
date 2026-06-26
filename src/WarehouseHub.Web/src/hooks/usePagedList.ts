import { useCallback, useEffect, useState } from 'react';
import { messages } from '../config/messages';
import { apiClient, type ApiResponse } from '../api/client';
import type { PagedResult } from '../types/management';

function normalizeRow<T>(row: T): T {
  const record = row as Record<string, unknown>;
  if (record.publicId != null) {
    return { ...row, publicId: String(record.publicId) };
  }
  return row;
}

export function usePagedList<T>(endpoint: string, search: string, pageSize = 25, extraQuery = '') {
  const [items, setItems] = useState<T[]>([]);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [page, setPage] = useState(0);
  const [size, setSize] = useState(pageSize);
  const [totalCount, setTotalCount] = useState(0);

  useEffect(() => {
    setPage(0);
  }, [search, endpoint, extraQuery]);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const params = new URLSearchParams({
          pageNumber: String(page + 1),
          pageSize: String(size),
        });
        if (search.trim()) {
          params.set('search', search.trim());
        }
        if (extraQuery) {
          const extra = extraQuery.startsWith('&') ? extraQuery.slice(1) : extraQuery;
          new URLSearchParams(extra).forEach((value, key) => {
            params.set(key, value);
          });
        }

        const response = await apiClient.get<ApiResponse<PagedResult<T>>>(
          `${endpoint}?${params.toString()}`,
        );

        if (cancelled) return;

        setItems(response.data.data.items.map(normalizeRow));
        setTotalCount(response.data.data.totalCount);
      } catch {
        if (cancelled) return;
        setError(messages.loadFailed.list);
        setItems([]);
        setTotalCount(0);
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    };

    void load();

    return () => {
      cancelled = true;
    };
  }, [endpoint, search, page, size, extraQuery]);

  const reload = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const params = new URLSearchParams({
        pageNumber: String(page + 1),
        pageSize: String(size),
      });
      if (search.trim()) {
        params.set('search', search.trim());
      }
      if (extraQuery) {
        const extra = extraQuery.startsWith('&') ? extraQuery.slice(1) : extraQuery;
        new URLSearchParams(extra).forEach((value, key) => {
          params.set(key, value);
        });
      }

      const response = await apiClient.get<ApiResponse<PagedResult<T>>>(
        `${endpoint}?${params.toString()}`,
      );
      setItems(response.data.data.items.map(normalizeRow));
      setTotalCount(response.data.data.totalCount);
    } catch {
      setError(messages.loadFailed.list);
      setItems([]);
      setTotalCount(0);
    } finally {
      setLoading(false);
    }
  }, [endpoint, search, page, size, extraQuery]);

  return {
    items,
    error,
    loading,
    reload,
    page,
    setPage,
    pageSize: size,
    setPageSize: setSize,
    totalCount,
  };
}
