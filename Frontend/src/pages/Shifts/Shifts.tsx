import React, { useState, useEffect } from 'react';
import { useAuth } from '../../contexts/AuthContext';
import { shiftService, siteService } from '../../services';
import { Shift, ShiftStatus, Site } from '../../types';
import { ShiftCard } from '../../components/ShiftCard';
import styles from './Shifts.module.css';

export const Shifts: React.FC = () => {
  const { user } = useAuth();
  const [shifts, setShifts] = useState<Shift[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [sites, setSites] = useState<Site[]>([]);

  // Filtri
  const [statusFilter, setStatusFilter] = useState<ShiftStatus | ''>('');
  const [siteFilter, setSiteFilter] = useState<number | ''>('');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);

  const loadShifts = async () => {
    setLoading(true);
    setError('');

    try {
      const filter: any = { page, pageSize: 10 };

      if (statusFilter !== '') {
        filter.status = statusFilter;
      }

      if (siteFilter !== '') {
        filter.siteId = siteFilter;
      }

      // Employee vede solo i propri turni
      if (user?.role === 3) {
        filter.employeeId = user.id;
      }

      const response = await shiftService.getShifts(filter);
      setShifts(response.data);
      setTotalPages(response.totalPages);
    } catch (err: any) {
      setError(err.message || 'Errore nel caricamento dei turni');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadShifts();
  }, [page, statusFilter, siteFilter]);

  // Carica lista sedi disponibili
  useEffect(() => {
    const loadSites = async () => {
      try {
        const filter: any = {
          isActive: true,
          pageSize: 100,
        };

        // Owner vede solo le sedi della propria company
        if (user?.role === 1 && user?.companyId) {
          filter.companyId = user.companyId;
        }
        // SuperAdmin vede tutte le sedi (nessun filtro companyId)

        const response = await siteService.getSites(filter);
        setSites(response.data);
      } catch (err: any) {
        console.error('Errore nel caricamento delle sedi:', err);
      }
    };

    // Carica sedi solo per Owner e SuperAdmin
    if (user && user.role <= 1) {
      loadSites();
    }
  }, [user?.role, user?.companyId]);

  const handleClockIn = async (id: number) => {
    try {
      await shiftService.clockIn(id);
      alert('Clock in effettuato con successo!');
      loadShifts();
    } catch (err: any) {
      alert(err.message || 'Errore nel clock in');
    }
  };

  const handleClockOut = async (id: number) => {
    try {
      await shiftService.clockOut(id);
      alert('Clock out effettuato con successo!');
      loadShifts();
    } catch (err: any) {
      alert(err.message || 'Errore nel clock out');
    }
  };

  const handleDelete = async (id: number) => {
    if (!window.confirm('Sei sicuro di voler cancellare questo turno?')) {
      return;
    }

    try {
      await shiftService.deleteShift(id);
      alert('Turno cancellato con successo');
      loadShifts();
    } catch (err: any) {
      alert(err.message || 'Errore nella cancellazione del turno');
    }
  };

  const canManageShifts = user && user.role <= 2;

  return (
    <div className={styles.shifts}>
      <div className={styles.header}>
        <h1>📅 Gestione Turni</h1>
        {canManageShifts && (
          <button className={styles.createButton}>
            ➕ Crea Turno
          </button>
        )}
      </div>

      <div className={styles.filters}>
        <div className={styles.filterGroup}>
          <label htmlFor="status">Stato:</label>
          <select
            id="status"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value as any);
              setPage(1);
            }}
            className={styles.select}
          >
            <option value="">Tutti</option>
            <option value={ShiftStatus.Scheduled}>Programmati</option>
            <option value={ShiftStatus.InProgress}>In Corso</option>
            <option value={ShiftStatus.Completed}>Completati</option>
            <option value={ShiftStatus.Cancelled}>Cancellati</option>
          </select>
        </div>

        {user && user.role <= 1 && (
          <div className={styles.filterGroup}>
            <label htmlFor="site">Sede:</label>
            <select
              id="site"
              value={siteFilter}
              onChange={(e) => {
                setSiteFilter(e.target.value ? parseInt(e.target.value) : '');
                setPage(1);
              }}
              className={styles.select}
            >
              <option value="">Tutte le sedi</option>
              {sites.map((site) => (
                <option key={site.id} value={site.id}>
                  {site.name}
                </option>
              ))}
            </select>
          </div>
        )}
      </div>

      {error && (
        <div className={styles.error}>
          ❌ {error}
        </div>
      )}

      {loading ? (
        <div className={styles.loading}>Caricamento turni...</div>
      ) : shifts.length === 0 ? (
        <div className={styles.empty}>
          <p>📭 Nessun turno trovato</p>
        </div>
      ) : (
        <>
          <div className={styles.grid}>
            {shifts.map((shift) => (
              <ShiftCard
                key={shift.id}
                shift={shift}
                onClockIn={user?.role === 3 ? handleClockIn : undefined}
                onClockOut={user?.role === 3 ? handleClockOut : undefined}
                onDelete={canManageShifts ? handleDelete : undefined}
                showActions={true}
              />
            ))}
          </div>

          {totalPages > 1 && (
            <div className={styles.pagination}>
              <button
                onClick={() => setPage(page - 1)}
                disabled={page === 1}
                className={styles.pageButton}
              >
                ← Precedente
              </button>
              <span className={styles.pageInfo}>
                Pagina {page} di {totalPages}
              </span>
              <button
                onClick={() => setPage(page + 1)}
                disabled={page === totalPages}
                className={styles.pageButton}
              >
                Successiva →
              </button>
            </div>
          )}
        </>
      )}
    </div>
  );
};

Shifts.displayName = 'Shifts';
