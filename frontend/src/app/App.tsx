import { useQuery } from '@tanstack/react-query';
import {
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
  Monitor,
  Moon,
  PanelLeftClose,
  PanelLeftOpen,
  Router,
  Cable,
  Radio,
  RefreshCw,
  Settings2,
  Shield,
  ShieldCheck,
  Target,
  Sun,
} from 'lucide-react';
import { lazy, Suspense, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate, NavLink, Route, Routes, useLocation } from 'react-router';
import brandDark from '../assets/brand/wirevanta-dark.svg?no-inline';
import brandLight from '../assets/brand/wirevanta-light.svg?no-inline';
import { getHealth, setNativeLocale } from '../core/bridge';
import {
  isLanguage,
  languages,
  themes,
  usePreferences,
} from '../core/preferences';
import { Tooltip } from '../shared/ui/Tooltip';
import { PageHeader } from '../shared/ui/PageHeader';
import { StatusNotice } from '../shared/ui/StatusNotice';
import { RatePanel } from '../features/traffic/RatePanel';
import { DashboardQuota } from '../features/history/QuotaSummary';
import { NotificationPump } from '../features/operations/NotificationPump';
import {
  AdaptersPage,
  ApplicationsPage,
  ConnectionsPage,
  DesktopSettings,
  DevicesPage,
  DiagnosticsPage,
  FirewallPage,
  HistoryPage,
  NotificationsPage,
  QualityPage,
  QuotasPage,
  ReportsPage,
  SecurityPage,
  TrafficPage,
} from './routes';

const navigation = [
  {
    group: 'monitoringGroup',
    path: '/',
    label: 'overview',
    Icon: LayoutDashboard,
  },
  {
    group: 'monitoringGroup',
    path: '/traffic',
    label: 'traffic',
    Icon: ArrowDownUp,
  },
  {
    group: 'monitoringGroup',
    path: '/applications',
    label: 'applications',
    Icon: AppWindow,
  },
  {
    group: 'networkGroup',
    path: '/connections',
    label: 'connections',
    Icon: Network,
  },
  { group: 'networkGroup', path: '/devices', label: 'devices', Icon: Router },
  { group: 'networkGroup', path: '/adapters', label: 'adapters', Icon: Cable },
  { group: 'networkGroup', path: '/quality', label: 'quality', Icon: Gauge },
  {
    group: 'protectionGroup',
    path: '/firewall',
    label: 'firewall',
    Icon: Shield,
  },
  {
    group: 'protectionGroup',
    path: '/security',
    label: 'security',
    Icon: ShieldCheck,
  },
  {
    group: 'insightsGroup',
    path: '/history',
    label: 'history',
    Icon: CalendarDays,
  },
  {
    group: 'insightsGroup',
    path: '/analytics',
    label: 'analytics',
    Icon: ChartNoAxesCombined,
  },
  { group: 'insightsGroup', path: '/quotas', label: 'quotas', Icon: Target },
  {
    group: 'insightsGroup',
    path: '/reports',
    label: 'reports',
    Icon: FileDown,
  },
  {
    group: 'systemGroup',
    path: '/diagnostics',
    label: 'diagnostics',
    Icon: Stethoscope,
  },
  {
    group: 'systemGroup',
    path: '/notifications',
    label: 'notifications',
    Icon: Bell,
  },
  {
    group: 'systemGroup',
    path: '/settings',
    label: 'settings',
    Icon: Settings2,
  },
  { group: 'systemGroup', path: '/about', label: 'about', Icon: CircleHelp },
] as const;
const groups = Array.from(new Set(navigation.map((item) => item.group)));
const themeIcons = { light: Sun, dark: Moon, system: Monitor };
const DashboardActivity = lazy(() =>
  import('../features/traffic/DashboardActivity').then((module) => ({
    default: module.DashboardActivity,
  })),
);
const DashboardMeasurementHealth = lazy(() =>
  import('../features/traffic/DashboardActivity').then((module) => ({
    default: module.DashboardMeasurementHealth,
  })),
);
const DashboardProtection = lazy(() =>
  import('../features/traffic/DashboardActivity').then((module) => ({
    default: module.DashboardProtection,
  })),
);
const DesktopReaders = lazy(() =>
  import('../features/settings/DesktopReaders').then((module) => ({
    default: module.DesktopReaders,
  })),
);

export function App() {
  const { t, i18n } = useTranslation();
  const { theme, language, patch } = usePreferences();
  const [compact, setCompact] = useState(false);
  const { pathname, key } = useLocation();
  const openedKey = useRef(key);
  const page = navigation.find((item) => item.path === pathname);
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
    void setNativeLocale(language).catch(() => undefined);
  }, [language, i18n]);

  // Runs after the new page is committed, so a screen reader hears its name and not the previous one.
  useEffect(() => {
    if (openedKey.current === key) return;
    openedKey.current = key;
    document.getElementById('page-content')?.focus({ preventScroll: true });
    window.scrollTo({ top: 0, left: 0, behavior: 'instant' });
  }, [key]);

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
  const connectionCopy = (
    <>
      <h2 id="connection-title">
        {t(state === 'ready' ? 'connected' : status)}
      </h2>
      {status !== 'versionMismatch' && (
        <p>
          {t(
            state === 'ready'
              ? 'readyHint'
              : status === 'permissionRequired'
                ? 'readersExplanation'
                : state === 'stopped'
                  ? 'serviceStoppedHint'
                  : query.isPending || state === 'starting'
                    ? 'working'
                    : 'waitingHint',
          )}
        </p>
      )}
    </>
  );

  return (
    <div className="workspace" data-compact={compact}>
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
        <div className="rail-header">
          <div className="brand">
            <img
              src={brandDark}
              className="brand-icon brand-icon-dark"
              alt=""
              width={24}
              height={24}
            />
            <img
              src={brandLight}
              className="brand-icon brand-icon-light"
              alt=""
              width={24}
              height={24}
            />
            <span>WireVanta</span>
          </div>
          <button
            type="button"
            className="icon-button rail-toggle"
            aria-label={t(compact ? 'expandNavigation' : 'collapseNavigation')}
            title={t(compact ? 'expandNavigation' : 'collapseNavigation')}
            onClick={() => setCompact(!compact)}
          >
            {compact ? (
              <PanelLeftOpen size={17} />
            ) : (
              <PanelLeftClose size={17} />
            )}
          </button>
        </div>
        <nav aria-label={t('navigation')}>
          {groups.map((group) => (
            <div
              className="rail-group"
              key={group}
              role="group"
              aria-label={t(group)}
            >
              <span className="rail-section" aria-hidden="true">
                {t(group)}
              </span>
              {navigation
                .filter((item) => item.group === group)
                .map(({ path, label, Icon }) => (
                  <NavLink
                    key={path}
                    to={path}
                    end={path === '/'}
                    aria-label={t(label)}
                  >
                    {/* A title on the link itself makes Narrator read the name twice. */}
                    <i
                      className="rail-hint"
                      title={t(label)}
                      aria-hidden="true"
                    />
                    <Icon size={18} strokeWidth={1.75} />
                    <span aria-hidden="true">{t(label)}</span>
                  </NavLink>
                ))}
            </div>
          ))}
        </nav>
      </aside>
      <div className="surface">
        <header className="toolbar">
          <div className="service-caption">
            <Radio size={16} />
            <span>{t('localService')}</span>
          </div>
          <div className="toolbar-actions">
            <span className="service-state" data-state={status} role="status">
              <i aria-hidden="true" />
              {t(status)}
            </span>
            <Tooltip label={t('refresh')}>
              <button
                type="button"
                className="icon-button"
                onClick={() => void query.refetch({ cancelRefetch: false })}
                aria-label={t('refresh')}
              >
                <RefreshCw size={17} />
              </button>
            </Tooltip>
          </div>
        </header>
        <main
          className="page"
          id="page-content"
          tabIndex={-1}
          aria-label={page && t(page.label)}
        >
          <Suspense
            fallback={<StatusNotice kind="loading" title={t('working')} />}
          >
            <Routes>
              <Route
                index
                element={
                  <>
                    <PageHeader title={t('overview')} />
                    <div className="overview-layout">
                      <div className="overview-traffic">
                        <RatePanel overview />
                        <Suspense fallback={null}>
                          <DashboardActivity />
                        </Suspense>
                      </div>
                      <div className="overview-aside">
                        <section
                          className="overview-status"
                          aria-label={t('serviceConnection')}
                        >
                          <div className="connection-copy" data-state={status}>
                            {query.isError && status !== 'versionMismatch' ? (
                              <Suspense fallback={connectionCopy}>
                                <DesktopReaders fallback={connectionCopy} />
                              </Suspense>
                            ) : (
                              connectionCopy
                            )}
                          </div>
                          <details className="service-details">
                            <summary>
                              <span>{t('serviceConnection')}</span>
                              <strong aria-live="polite">{t(status)}</strong>
                            </summary>
                            <dl className="details">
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
                          </details>
                        </section>
                        <Suspense fallback={null}>
                          <DashboardMeasurementHealth />
                        </Suspense>
                        <DashboardQuota />
                        <Suspense fallback={null}>
                          <DashboardProtection />
                        </Suspense>
                      </div>
                    </div>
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
                    <PageHeader title={t('settings')} />
                    <div className="settings-layout">
                      <section
                        className="settings"
                        aria-labelledby="settings-title"
                      >
                        <h2 id="settings-title">{t('appearance')}</h2>
                        <p>{t('settingsDescription')}</p>
                        <fieldset className="theme-options">
                          <legend>{t('theme')}</legend>
                          <div className="segmented-control">
                            {themes.map((value) => {
                              const Icon = themeIcons[value];
                              return (
                                <label key={value}>
                                  <input
                                    type="radio"
                                    name="wirevanta-theme"
                                    value={value}
                                    checked={theme === value}
                                    onChange={() => patch({ theme: value })}
                                  />
                                  <span>
                                    <Icon size={15} aria-hidden="true" />
                                    {t(value)}
                                  </span>
                                </label>
                              );
                            })}
                          </div>
                        </fieldset>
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
                                  {
                                    en: 'English',
                                    de: 'Deutsch',
                                    tr: 'Türkçe',
                                  }[value]
                                }
                              </option>
                            ))}
                          </select>
                        </label>
                      </section>
                      <DesktopSettings />
                    </div>
                  </>
                }
              />
              <Route
                path="/about"
                element={
                  <>
                    <PageHeader title={t('about')} />
                    <div className="about-layout">
                      <section className="settings about-product">
                        <h2>
                          <img
                            src={brandDark}
                            className="brand-icon brand-icon-dark"
                            alt=""
                            width={28}
                            height={28}
                          />
                          <img
                            src={brandLight}
                            className="brand-icon brand-icon-light"
                            alt=""
                            width={28}
                            height={28}
                          />
                          WireVanta
                          <span className="mono">{__WIREVANTA_VERSION__}</span>
                        </h2>
                        <p>{t('aboutDescription')}</p>
                        <dl className="details">
                          <div>
                            <dt>{t('protocol')}</dt>
                            <dd className="mono">
                              {query.data
                                ? `${query.data.protocolMajor}.${query.data.protocolMinor}`
                                : '—'}
                            </dd>
                          </div>
                          <div>
                            <dt>{t('transport')}</dt>
                            <dd>{t('transportValue')}</dd>
                          </div>
                        </dl>
                      </section>
                      <section className="settings">
                        <h2>{t('privacy')}</h2>
                        <p>{t('privacyValue')}</p>
                      </section>
                    </div>
                  </>
                }
              />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
          </Suspense>
        </main>
      </div>
    </div>
  );
}
