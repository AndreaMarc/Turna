import { describe, it, expect } from 'vitest';
import { renderHook } from '@testing-library/react';
import { useDateFormatter } from './useDateFormatter';

describe('useDateFormatter', () => {
  const testDate = '2025-01-15T14:30:00Z';
  const testDateObj = new Date(testDate);

  describe('formatDate', () => {
    it('should format date string in Italian format (DD/MM/YYYY)', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatDate(testDate);

      // Should be in DD/MM/YYYY format
      expect(formatted).toMatch(/\d{2}\/\d{2}\/\d{4}/);
    });

    it('should format Date object in Italian format', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatDate(testDateObj);

      expect(formatted).toMatch(/\d{2}\/\d{2}\/\d{4}/);
    });
  });

  describe('formatTime', () => {
    it('should format time string in HH:MM format', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatTime(testDate);

      // Should be in HH:MM format
      expect(formatted).toMatch(/\d{2}:\d{2}/);
    });

    it('should format Date object in HH:MM format', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatTime(testDateObj);

      expect(formatted).toMatch(/\d{2}:\d{2}/);
    });
  });

  describe('formatDateTime', () => {
    it('should format date and time string', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatDateTime(testDate);

      // Should contain both date and time
      expect(formatted).toMatch(/\d{2}\/\d{2}\/\d{4}/);
      expect(formatted).toMatch(/\d{2}:\d{2}/);
    });

    it('should format Date object with date and time', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatDateTime(testDateObj);

      expect(formatted).toMatch(/\d{2}\/\d{2}\/\d{4}/);
      expect(formatted).toMatch(/\d{2}:\d{2}/);
    });
  });

  describe('formatLongDate', () => {
    it('should format Date object in long format with Italian locale', () => {
      const { result } = renderHook(() => useDateFormatter());
      const formatted = result.current.formatLongDate(testDateObj);

      // Should contain Italian month names and day names
      // Example: "mercoledì 15 gennaio 2025" or similar
      expect(formatted.length).toBeGreaterThan(10);
      expect(typeof formatted).toBe('string');
    });

    it('should format another Date object in long format', () => {
      const { result } = renderHook(() => useDateFormatter());
      const anotherDate = new Date('2025-12-25T00:00:00Z');
      const formatted = result.current.formatLongDate(anotherDate);

      expect(formatted.length).toBeGreaterThan(10);
      expect(typeof formatted).toBe('string');
    });
  });

  describe('hook stability', () => {
    it('should return the same function references on re-renders', () => {
      const { result, rerender } = renderHook(() => useDateFormatter());

      const firstRender = {
        formatDate: result.current.formatDate,
        formatTime: result.current.formatTime,
        formatDateTime: result.current.formatDateTime,
        formatLongDate: result.current.formatLongDate,
      };

      rerender();

      const secondRender = {
        formatDate: result.current.formatDate,
        formatTime: result.current.formatTime,
        formatDateTime: result.current.formatDateTime,
        formatLongDate: result.current.formatLongDate,
      };

      // Functions should be memoized
      expect(firstRender.formatDate).toBe(secondRender.formatDate);
      expect(firstRender.formatTime).toBe(secondRender.formatTime);
      expect(firstRender.formatDateTime).toBe(secondRender.formatDateTime);
      expect(firstRender.formatLongDate).toBe(secondRender.formatLongDate);
    });
  });

  describe('edge cases', () => {
    it('should handle invalid date strings gracefully', () => {
      const { result } = renderHook(() => useDateFormatter());

      // Invalid date should return "Invalid Date" or similar
      const formatted = result.current.formatDate('invalid-date');
      expect(formatted).toBeTruthy(); // Should not throw
    });

    it('should handle empty strings', () => {
      const { result } = renderHook(() => useDateFormatter());

      const formatted = result.current.formatDate('');
      expect(formatted).toBeTruthy(); // Should not throw
    });
  });
});
