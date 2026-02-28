import React from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../../contexts/AuthContext';
import styles from './Layout.module.css';

interface LayoutProps {
  children: React.ReactNode;
}

/**
 * Layout principale dell'applicazione con Navbar
 */
export const Layout: React.FC<LayoutProps> = ({ children }) => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  return (
    <div className={styles.layout}>
      <nav className={styles.navbar}>
        <div className={styles.navContent}>
          <Link to="/dashboard" className={styles.logo}>
            🔄 Turna
          </Link>

          <div className={styles.navLinks}>
            <Link to="/dashboard" className={styles.navLink}>
              📊 Dashboard
            </Link>
            <Link to="/shifts" className={styles.navLink}>
              📅 Turni
            </Link>
            <Link to="/calendar" className={styles.navLink}>
              🗓️ Calendario
            </Link>
            <Link to="/requests" className={styles.navLink}>
              📋 Richieste
            </Link>
            <Link to="/emergency-reports" className={styles.navLink}>
              🚨 Segnalazioni
            </Link>
            {user && user.role <= 2 && (
              <>
                <Link to="/sites-overview" className={styles.navLink}>
                  📊 Stato Sedi
                </Link>
                <Link to="/users" className={styles.navLink}>
                  👥 Utenti
                </Link>
              </>
            )}
            {user && user.role <= 1 && (
              <Link to="/sites" className={styles.navLink}>
                🏢 Sedi
              </Link>
            )}
          </div>

          <div className={styles.navRight}>
            <div className={styles.userInfo}>
              <span className={styles.userName}>{user?.fullName}</span>
              <span className={styles.userRole}>
                {user?.role === 0 && 'SuperAdmin'}
                {user?.role === 1 && 'Owner'}
                {user?.role === 2 && 'Manager'}
                {user?.role === 3 && 'Employee'}
              </span>
            </div>
            <button onClick={handleLogout} className={styles.logoutButton}>
              Esci
            </button>
          </div>
        </div>
      </nav>

      <main className={styles.main}>{children}</main>
    </div>
  );
};

Layout.displayName = 'Layout';
