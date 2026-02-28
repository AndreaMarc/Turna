import React, { useState, useEffect } from 'react';
import './styles/App.css';
import { apiClient } from './services';

const App: React.FC = () => {
  const [apiStatus, setApiStatus] = useState<'checking' | 'connected' | 'error'>('checking');
  const [apiMessage, setApiMessage] = useState('');

  useEffect(() => {
    // Test connessione API
    const testApiConnection = async () => {
      try {
        const response = await apiClient.get('/health');
        setApiStatus('connected');
        setApiMessage('API Backend connesso con successo!');
        console.log('✅ Backend health check:', response);
      } catch (error) {
        setApiStatus('error');
        setApiMessage('Impossibile connettersi al backend. Verifica che sia avviato su https://localhost:5001');
        console.error('❌ Backend connection error:', error);
      }
    };

    testApiConnection();
  }, []);

  return (
    <div className="app">
      <header className="app-header">
        <h1>🔄 Turna</h1>
        <p>Sistema di Gestione Turni</p>
      </header>
      <main className="app-main">
        <div className="welcome-card">
          <h2>Benvenuto in Turna!</h2>
          <p>
            Il sistema è stato inizializzato con successo.
            <br />
            Frontend e Backend sono pronti per lo sviluppo.
          </p>

          <div className={`api-status ${apiStatus}`}>
            <h3>Stato Connessione API:</h3>
            {apiStatus === 'checking' && <p>⏳ Verificando connessione...</p>}
            {apiStatus === 'connected' && (
              <>
                <p>✅ {apiMessage}</p>
                <p>Endpoint: {import.meta.env.VITE_API_URL}</p>
              </>
            )}
            {apiStatus === 'error' && (
              <>
                <p>❌ {apiMessage}</p>
                <p>Endpoint: {import.meta.env.VITE_API_URL}</p>
              </>
            )}
          </div>

          <div className="next-steps">
            <h3>Prossimi passi:</h3>
            <ul>
              <li>✅ Backend API completato</li>
              <li>✅ Servizi API integrati</li>
              <li>⏳ Creare componenti React</li>
              <li>⏳ Implementare autenticazione</li>
              <li>⏳ Creare dashboard per ruoli</li>
            </ul>
          </div>
        </div>
      </main>
    </div>
  );
};

export default App;
