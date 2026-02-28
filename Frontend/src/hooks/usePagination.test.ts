import { describe, it, expect, beforeEach } from 'vitest';
import { renderHook, act } from '@testing-library/react';
import { usePagination } from './usePagination';

describe('usePagination', () => {
  it('should initialize with page 1 and totalPages 1', () => {
    const { result } = renderHook(() => usePagination());

    expect(result.current.page).toBe(1);
    expect(result.current.totalPages).toBe(1);
  });

  it('should update total pages', () => {
    const { result } = renderHook(() => usePagination());

    act(() => {
      result.current.setTotalPages(5);
    });

    expect(result.current.totalPages).toBe(5);
  });

  it('should go to next page when not on last page', () => {
    const { result } = renderHook(() => usePagination());

    act(() => {
      result.current.setTotalPages(3);
    });

    act(() => {
      result.current.nextPage();
    });

    expect(result.current.page).toBe(2);
  });

  it('should not go beyond last page', () => {
    const { result } = renderHook(() => usePagination());

    act(() => {
      result.current.setTotalPages(2);
    });

    act(() => {
      result.current.nextPage();
      result.current.nextPage();
      result.current.nextPage(); // Try to go beyond
    });

    expect(result.current.page).toBe(2);
  });

  it('should go to previous page when not on first page', () => {
    const { result } = renderHook(() => usePagination());

    act(() => {
      result.current.setTotalPages(3);
    });

    act(() => {
      result.current.nextPage();
      result.current.nextPage();
    });

    expect(result.current.page).toBe(3);

    act(() => {
      result.current.previousPage();
    });

    expect(result.current.page).toBe(2);
  });

  it('should not go below first page', () => {
    const { result } = renderHook(() => usePagination());

    act(() => {
      result.current.previousPage();
      result.current.previousPage();
    });

    expect(result.current.page).toBe(1);
  });

  it('should reset to page 1', () => {
    const { result, rerender } = renderHook(() => usePagination());

    act(() => {
      result.current.setTotalPages(5);
    });

    rerender();

    act(() => {
      result.current.nextPage();
    });

    rerender();

    act(() => {
      result.current.nextPage();
    });

    rerender();

    expect(result.current.page).toBe(3);

    act(() => {
      result.current.resetPage();
    });

    expect(result.current.page).toBe(1);
  });

  it('should correctly identify first page', () => {
    const { result, rerender } = renderHook(() => usePagination());

    expect(result.current.isFirstPage).toBe(true);

    act(() => {
      result.current.setTotalPages(3);
    });

    rerender();

    act(() => {
      result.current.nextPage();
    });

    rerender();

    expect(result.current.isFirstPage).toBe(false);
  });

  it('should correctly identify last page', () => {
    const { result } = renderHook(() => usePagination());

    act(() => {
      result.current.setTotalPages(3);
    });

    expect(result.current.isLastPage).toBe(false);

    act(() => {
      result.current.nextPage();
      result.current.nextPage();
    });

    expect(result.current.isLastPage).toBe(true);
  });

  it('should correctly identify multiple pages', () => {
    const { result } = renderHook(() => usePagination());

    expect(result.current.hasMultiplePages).toBe(false);

    act(() => {
      result.current.setTotalPages(2);
    });

    expect(result.current.hasMultiplePages).toBe(true);
  });
});
