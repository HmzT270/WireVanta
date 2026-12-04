import { lazy } from 'react';

const traffic = () => import('../features/traffic/TrafficPages');
const network = () => import('../features/network/NetworkPages');
const firewall = () => import('../features/firewall/FirewallPages');
const operations = () => import('../features/operations/OperationsPages');

export const TrafficPage = lazy(() =>
  traffic().then(({ TrafficPage }) => ({ default: TrafficPage })),
);
export const ApplicationsPage = lazy(() =>
  traffic().then(({ ApplicationsPage }) => ({ default: ApplicationsPage })),
);
export const ConnectionsPage = lazy(() =>
  traffic().then(({ ConnectionsPage }) => ({ default: ConnectionsPage })),
);
export const DevicesPage = lazy(() =>
  network().then(({ DevicesPage }) => ({ default: DevicesPage })),
);
export const AdaptersPage = lazy(() =>
  network().then(({ AdaptersPage }) => ({ default: AdaptersPage })),
);
export const QualityPage = lazy(() =>
  network().then(({ QualityPage }) => ({ default: QualityPage })),
);
export const FirewallPage = lazy(() =>
  firewall().then(({ FirewallPage }) => ({ default: FirewallPage })),
);
export const SecurityPage = lazy(() =>
  firewall().then(({ SecurityPage }) => ({ default: SecurityPage })),
);
export const HistoryPage = lazy(() =>
  import('../features/history/HistoryPages').then(({ HistoryPage }) => ({
    default: HistoryPage,
  })),
);
export const QuotasPage = lazy(() =>
  import('../features/history/QuotaPage').then(({ QuotasPage }) => ({
    default: QuotasPage,
  })),
);
export const ReportsPage = lazy(() =>
  operations().then(({ ReportsPage }) => ({ default: ReportsPage })),
);
export const DiagnosticsPage = lazy(() =>
  operations().then(({ DiagnosticsPage }) => ({ default: DiagnosticsPage })),
);
export const NotificationsPage = lazy(() =>
  operations().then(({ NotificationsPage }) => ({
    default: NotificationsPage,
  })),
);
export const DesktopSettings = lazy(() =>
  import('../features/settings/DesktopSettings').then(
    ({ DesktopSettings }) => ({
      default: DesktopSettings,
    }),
  ),
);
