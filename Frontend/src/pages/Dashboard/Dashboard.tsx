import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../contexts/AuthContext';
import { CheckInOut } from '../../components/CheckInOut/CheckInOut';
import { USER_ROLES } from '../../constants';
import styles from './Dashboard.module.css';

export const Dashboard: React.FC = () => {
  const { user } = useAuth();
  const navigate = useNavigate();

  const getRoleDescription = () => {
    switch (user?.role) {
      case 0:
        return 'Hai accesso completo a tutte le funzionalità del sistema';
      case 1:
        return 'Puoi gestire la tua azienda, le sedi e i dipendenti';
      case 2:
        return 'Puoi gestire i turni e i dipendenti della tua sede';
      case 3:
        return 'Puoi visualizzare i tuoi turni e fare richieste';
      default:
        return '';
    }
  };

  return (
    <div className={styles.dashboard}>
      <div className={styles.header}>
        <h1>Benvenuto, {user?.firstName}!</h1>
        <p className={styles.subtitle}>{getRoleDescription()}</p>
      </div>

      <div className={styles.statsGrid}>
        <div className={styles.statCard}>
          <div className={styles.statIcon}>📅</div>
          <div className={styles.statInfo}>
            <h3>Turni Oggi</h3>
            <p className={styles.statValue}>0</p>
          </div>
        </div>

        <div className={styles.statCard}>
          <div className={styles.statIcon}>⏰</div>
          <div className={styles.statInfo}>
            <h3>Ore Lavorate</h3>
            <p className={styles.statValue}>0h</p>
          </div>
        </div>

        <div className={styles.statCard}>
          <div className={styles.statIcon}>📝</div>
          <div className={styles.statInfo}>
            <h3>Richieste Pendenti</h3>
            <p className={styles.statValue}>0</p>
          </div>
        </div>

        <div className={styles.statCard}>
          <div className={styles.statIcon}>🔔</div>
          <div className={styles.statInfo}>
            <h3>Notifiche</h3>
            <p className={styles.statValue}>0</p>
          </div>
        </div>
      </div>

      {/* Check-In/Out per Employee */}
      {user && user.role === USER_ROLES.EMPLOYEE && (
        <div className={styles.checkInOutSection}>
          <CheckInOut />
        </div>
      )}

      <div className={styles.quickActions}>
        <h2>Azioni Rapide</h2>
        <div className={styles.actionsGrid}>
          <button className={styles.actionButton} onClick={() => navigate('/shifts')}>
            <span className={styles.actionIcon}>📅</span>
            <span>Visualizza Turni</span>
          </button>

          {user && user.role === USER_ROLES.EMPLOYEE && (
            <button className={styles.actionButton} onClick={() => navigate('/requests')}>
              <span className={styles.actionIcon}>✉️</span>
              <span>Nuova Richiesta</span>
            </button>
          )}

          {user && user.role <= USER_ROLES.MANAGER && (
            <>
              <button className={styles.actionButton} onClick={() => navigate('/shifts')}>
                <span className={styles.actionIcon}>➕</span>
                <span>Crea Turno</span>
              </button>
              <button className={styles.actionButton} onClick={() => navigate('/users')}>
                <span className={styles.actionIcon}>👥</span>
                <span>Gestisci Utenti</span>
              </button>
            </>
          )}
        </div>
      </div>

      <div className={styles.infoSection}>
        <h2>Informazioni Account</h2>
        <div className={styles.infoGrid}>
          <div className={styles.infoItem}>
            <strong>Nome:</strong> {user?.fullName}
          </div>
          <div className={styles.infoItem}>
            <strong>Email:</strong> {user?.email}
          </div>
          <div className={styles.infoItem}>
            <strong>Ruolo:</strong>{' '}
            {user?.role === 0 && 'SuperAdmin'}
            {user?.role === 1 && 'Owner'}
            {user?.role === 2 && 'Manager'}
            {user?.role === 3 && 'Employee'}
          </div>
          {user?.companyName && (
            <div className={styles.infoItem}>
              <strong>Azienda:</strong> {user.companyName}
            </div>
          )}
          {user?.siteName && (
            <div className={styles.infoItem}>
              <strong>Sede:</strong> {user.siteName}
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

Dashboard.displayName = 'Dashboard';
