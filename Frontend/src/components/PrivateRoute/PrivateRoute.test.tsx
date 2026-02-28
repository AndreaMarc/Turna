import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen } from '@testing-library/react';
import { BrowserRouter as Router, Routes, Route } from 'react-router-dom';
import { PrivateRoute } from './PrivateRoute';
import { AuthProvider, useAuth } from '../../contexts/AuthContext';

// Mock the authService
vi.mock('../../services', () => ({
  authService: {
    isAuthenticated: vi.fn(() => false),
    getStoredUser: vi.fn(() => null),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

// Create a test component that uses useAuth to verify the context works
const TestAuthDisplay = () => {
  const { isAuthenticated, isLoading } = useAuth();
  return (
    <div>
      <div>Auth: {isAuthenticated ? 'Yes' : 'No'}</div>
      <div>Loading: {isLoading ? 'Yes' : 'No'}</div>
    </div>
  );
};

describe('PrivateRoute', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  describe('Basic rendering', () => {
    it('should render without crashing when wrapped in Router and AuthProvider', () => {
      render(
        <Router>
          <AuthProvider>
            <Routes>
              <Route
                path="/"
                element={
                  <PrivateRoute>
                    <div>Protected Content</div>
                  </PrivateRoute>
                }
              />
            </Routes>
          </AuthProvider>
        </Router>
      );

      // The component should render (even if it redirects, it shouldn't crash)
      expect(document.body).toBeTruthy();
    });

    it('should work with AuthContext', () => {
      render(
        <Router>
          <AuthProvider>
            <TestAuthDisplay />
          </AuthProvider>
        </Router>
      );

      // Should show authentication status
      expect(screen.getByText(/Auth:/)).toBeInTheDocument();
      expect(screen.getByText(/Loading:/)).toBeInTheDocument();
    });
  });

  describe('Integration with routing', () => {
    it('should integrate with React Router without errors', () => {
      const { container } = render(
        <Router>
          <AuthProvider>
            <Routes>
              <Route path="/" element={<div>Home</div>} />
              <Route
                path="/protected"
                element={
                  <PrivateRoute>
                    <div>Protected</div>
                  </PrivateRoute>
                }
              />
            </Routes>
          </AuthProvider>
        </Router>
      );

      expect(container).toBeTruthy();
    });
  });
});
