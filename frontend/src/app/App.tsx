import { useQuery } from '@tanstack/react-query';
import {
  Activity,
  ArrowDownUp,
  Bell,
  AppWindow,
  CircleHelp,
  ChartNoAxesCombined,
  CalendarDays,
  Gauge,
  FileDown,
  Stethoscope,
  LayoutDashboard,
  Network,
  Router,
  Cable,
  Radio,
  RefreshCw,
  Settings2,
  Shield,
  ShieldCheck,
  Target,
} from 'lucide-react';
import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate, NavLink, Route, Routes } from 'react-router';
import { getHealth } from '../core/bridge';
import {
  isLanguage,
  isTheme,
  languages,
  themes,
  usePreferences,
} from '../core/preferences';
import { Tooltip } from '../shared/ui/Tooltip';
import { FirewallPage, SecurityPage } from '../features/firewall/FirewallPages';
import {
  DiagnosticsPage,
  NotificationPump,
  NotificationsPage,
  ReportsPage,
} from '../features/operations/OperationsPages';
import { HistoryPage } from '../features/history/HistoryPages';
import { DashboardQuota, QuotasPage } from '../features/history/QuotaPage';
import {
  AdaptersPage,
  DevicesPage,
  QualityPage,
} from '../features/network/NetworkPages';
import {
  ApplicationsPage,
  ConnectionsPage,
  RatePanel,
  TrafficPage,
} from '../features/traffic/TrafficPages';

const navigation = [
  { path: '/', label: 'overview', Icon: LayoutDashboard },
  { path: '/traffic', label: 'traffic', Icon: ArrowDownUp },
  { path: '/applications', label: 'applications', Icon: AppWindow },
  { path: '/connections', label: 'connections', Icon: Network },
  { path: '/devices', label: 'devices', Icon: Router },
  { path: '/adapters', label: 'adapters', Icon: Cable },
  { path: '/quality', label: 'quality', Icon: Gauge },
  { path: '/firewall', label: 'firewall', Icon: Shield },
  { path: '/security', label: 'security', Icon: ShieldCheck },
  { path: '/history', label: 'history', Icon: CalendarDays },
  { path: '/analytics', label: 'analytics', Icon: ChartNoAxesCombined },
  { path: '/quotas', label: 'quotas', Icon: Target },
  { path: '/reports', label: 'reports', Icon: FileDown },
  { path: '/diagnostics', label: 'diagnostics', Icon: Stethoscope },
  { path: '/notifications', label: 'notifications', Icon: Bell },
  { path: '/settings', label: 'settings', Icon: Settings2 },
  { path: '/about', label: 'about', Icon: CircleHelp },
] as const;

export function App() {
  const { t, i18n } = useTranslation();
  const { theme, language, patch } = usePreferences();
  const query = useQuery({
    queryKey: ['health'],
    queryFn: ({ signal }) => getHealth(signal),
    retry: false,
    refetchInterval: 4000,
  });

  useEffect(() => {
    const media = window.matchMedia('(prefers-color-scheme: dark)');
    const apply = () => {
      document.documentElement.dataset.theme =
        theme === 'system' ? (media.matches ? 'dark' : 'light') : theme;
    };
    apply();
    media.addEventListener('change', apply);
    return () => media.removeEventListener('change', apply);
  }, [theme]);

  useEffect(() => {
    document.documentElement.lang = language;
    void i18n.changeLanguage(language);
  }, [language, i18n]);

  const state = query.isError
    ? 'unavailable'
    : (query.data?.state ?? 'starting');
  const status =
    query.error?.message === 'PERMISSION_REQUIRED'
      ? 'permissionRequired'
      : query.error?.message === 'VERSION_MISMATCH'
        ? 'versionMismatch'
        : state;
  const responseTime = query.dataUpdatedAt
    ? new Intl.DateTimeFormat(language, {
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
      }).format(query.dataUpdatedAt)
    : t('noResponse');

  return (
    <div className="workspace">
      <NotificationPump />
      <a
        className="skip-link"
        href="#page-content"
        onClick={(event) => {
          event.preventDefault();
          document.getElementById('page-content')?.focus();
        }}
      >
        {t('skip')}
      </a>
      <aside className="rail">
        <div className="brand">
          <Activity size={23} strokeWidth={2.1} />
          <span>WireVanta</span>
        </div>
        <nav aria-label={t('navigation')}>
          {navigation.map(({ path, label, Icon }) => (
            <NavLink
              key={path}
              to={path}
              end={path === '/'}
              title={t(label)}
              aria-label={t(label)}
            >
              <Icon size={18} strokeWidth={1.75} />
              <span>{t(label)}</span>
            </NavLink>
          ))}
        </nav>
        <div className="rail-bottom">
          Windows <span>x64</span>
        </div>
      </aside>
      <div className="surface">
        <header className="toolbar">
          <div className="service-caption">
            <Radio size={16} />
            <span>{t('localService')}</span>
          </div>
          <div className="toolbar-actions">
            <span className="service-state" data-state={state}>
              <i aria-hidden="true" />
              {t(status)}
            </span>
            <Tooltip label={t('refresh')}>
              <button
                type="button"
                className="icon-button"
                onClick={() => void query.refetch()}
                disabled={query.isFetching}
                aria-label={t('refresh')}
              >
                <RefreshCw size={17} />
              </button>
            </Tooltip>
          </div>
        </header>
        <main className="page" id="page-content" tabIndex={-1}>
          <Routes>
            <Route
              index
              element={
                <>
                  <h1>{t('overview')}</h1>
                  <section
                    className="connection"
                    aria-labelledby="connection-title"
                  >
                    <div className="connection-copy">
                      <div className="connection-mark">
                        <Radio size={27} strokeWidth={1.5} />
                      </div>
                      <h2 id="connection-title">
                        {t(state === 'ready' ? 'connected' : 'waiting')}
                      </h2>
                      <p>
                        {t(
                          query.isPending
                            ? 'working'
                            : state === 'ready'
                              ? 'readyHint'
                              : 'waitingHint',
                        )}
                      </p>
                    </div>
                    <dl className="details">
                      <div>
                        <dt>{t('serviceConnection')}</dt>
                        <dd aria-live="polite">{t(status)}</dd>
                      </div>
                      <div>
                        <dt>{t('transport')}</dt>
                        <dd>{t('transportValue')}</dd>
                      </div>
                      <div>
                        <dt>{t('protocol')}</dt>
                        <dd className="mono">
                          {query.data
                            ? `${query.data.protocolMajor}.${query.data.protocolMinor}`
                            : '—'}
                        </dd>
                      </div>
                      <div>
                        <dt>{t('update')}</dt>
                        <dd className="mono">{responseTime}</dd>
                      </div>
                    </dl>
                  </section>
                  <RatePanel overview />
                  <DashboardQuota />
                </>
              }
            />
            <Route path="/traffic" element={<TrafficPage />} />
            <Route path="/applications" element={<ApplicationsPage />} />
            <Route path="/connections" element={<ConnectionsPage />} />
            <Route path="/devices" element={<DevicesPage />} />
            <Route path="/adapters" element={<AdaptersPage />} />
            <Route path="/quality" element={<QualityPage />} />
            <Route path="/firewall" element={<FirewallPage />} />
            <Route path="/security" element={<SecurityPage />} />
            <Route path="/history" element={<HistoryPage />} />
            <Route path="/analytics" element={<HistoryPage analytics />} />
            <Route path="/quotas" element={<QuotasPage />} />
            <Route path="/reports" element={<ReportsPage />} />
            <Route path="/diagnostics" element={<DiagnosticsPage />} />
            <Route path="/notifications" element={<NotificationsPage />} />
            <Route
              path="/settings"
              element={
                <>
                  <h1>{t('settings')}</h1>
                  <section
                    className="settings"
                    aria-labelledby="settings-title"
                  >
                    <h2 id="settings-title">{t('appearance')}</h2>
                    <p>{t('settingsDescription')}</p>
                    <label className="setting-row">
                      <span>{t('theme')}</span>
                      <select
                        value={theme}
                        onChange={(event) => {
                          if (isTheme(event.target.value))
                            patch({ theme: event.target.value });
                        }}
                      >
                        {themes.map((value) => (
                          <option value={value} key={value}>
                            {t(value)}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label className="setting-row">
                      <span>{t('language')}</span>
                      <select
                        value={language}
                        onChange={(event) => {
                          if (isLanguage(event.target.value))
                            patch({ language: event.target.value });
                        }}
                      >
                        {languages.map((value) => (
                          <option value={value} key={value}>
                            {
                              { en: 'English', de: 'Deutsch', tr: 'Türkçe' }[
                                value
                              ]
                            }
                          </option>
                        ))}
                      </select>
                    </label>
                  </section>
                </>
              }
            />
            <Route
              path="/about"
              element={
                <>
                  <h1>{t('about')}</h1>
                  <section className="settings">
                    <h2>WireVanta</h2>
                    <p>{t('aboutDescription')}</p>
                    <dl className="details">
                      <div>
                        <dt>{t('version')}</dt>
                        <dd className="mono">0.1.0-alpha</dd>
                      </div>
                      <div>
                        <dt>{t('privacy')}</dt>
                        <dd>{t('privacyValue')}</dd>
                      </div>
                    </dl>
                  </section>
                </>
              }
            />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </main>
      </div>
    </div>
  );
}
