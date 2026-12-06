import { Link } from 'react-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useFirewall, useSecurityActivity } from '../firewall/FirewallPages';
import { useNetwork } from '../network/NetworkPages';
import { formatBytes, useTelemetry } from './telemetry';

export function DashboardActivity() {
  const { t, i18n } = useTranslation();
  const traffic = useTelemetry();
  const network = useNetwork();
  const data = traffic.data;
  const quality = network.data?.quality;
  const number = new Intl.NumberFormat(i18n.language, {
    maximumFractionDigits: 1,
  });
  const count =
    data?.connectionStatus === 'ready'
      ? data.connections.filter(
          (row) => row.protocol === 'TCP' && row.state === 'Established',
        ).length
      : undefined;
  const samples = data?.applications.filter((item) => item.processId > 0) ?? [];
  const top = samples.slice(0, 5);
  return (
    <div className="dashboard-activity">
      <section className="measurement-panel">
        <h2>{t('networkGroup')}</h2>
        <dl className="details">
          <div>
            <dt>{t('establishedInSample')}</dt>
            <dd className="mono">
              {count === undefined ? '—' : number.format(count)}
            </dd>
          </div>
          <div>
            <dt>{t('gatewayQuality')}</dt>
            <dd className="mono">
              {quality?.roundTripMs === undefined
                ? '—'
                : `${number.format(quality.roundTripMs)} ms`}
            </dd>
          </div>
        </dl>
        <nav className="related-pages" aria-label={t('networkGroup')}>
          <Link to="/connections">{t('connections')}</Link>
          <Link to="/quality">{t('quality')}</Link>
        </nav>
      </section>
      <section className="measurement-panel">
        <div className="measurement-heading">
          <h2>{t('topApplicationsInSample')}</h2>
          <Link className="action-button" to="/applications">
            {t('applications')}
          </Link>
        </div>
        {top.length ? (
          <dl className="details dashboard-apps">
            {top.map((row) => (
              <div key={JSON.stringify([row.processId, row.name])}>
                <dt>
                  {row.name}
                  {top.some(
                    (other) => other !== row && other.name === row.name,
                  ) && (
                    <small className="mono dashboard-pid">
                      PID {row.processId}
                    </small>
                  )}
                </dt>
                <dd className="mono">
                  {formatBytes(
                    (
                      BigInt(row.downloadBytes) + BigInt(row.uploadBytes)
                    ).toString(),
                    i18n.language,
                  )}
                </dd>
              </div>
            ))}
          </dl>
        ) : (
          <p>
            {t(
              data?.attributionStatus === 'ready'
                ? 'noApplications'
                : 'measurementUnavailable',
            )}
          </p>
        )}
      </section>
    </div>
  );
}

export function DashboardMeasurementHealth() {
  const { t, i18n } = useTranslation();
  const query = useTelemetry();
  const sample = query.data;
  const observed = Number(sample?.observedUtcMs);
  const clock = new Intl.DateTimeFormat(i18n.language, { timeStyle: 'medium' });
  const state = sample?.attributionStatus;
  const etwStatus =
    state === 'ready'
      ? 'measurementReady'
      : state === 'degraded'
        ? 'measurementDegraded'
        : state === 'disabled'
          ? 'captureDisabled'
          : state === 'starting' || query.isPending
            ? 'working'
            : 'measurementUnavailable';
  return (
    <section className="measurement-panel overview-measurement">
      <div className="measurement-heading">
        <h2>{t('measurementHealth')}</h2>
        <span
          className="status-label"
          data-tone={
            query.isError || state === 'degraded'
              ? 'danger'
              : state === 'ready'
                ? 'positive'
                : 'neutral'
          }
        >
          {t(query.isError && sample ? 'staleMeasurement' : etwStatus)}
        </span>
      </div>
      <dl className="details">
        <div>
          <dt>{t('etwLost')}</dt>
          <dd className="mono">{sample?.etwLostEvents ?? '—'}</dd>
        </div>
        <div>
          <dt>{t('queueLost')}</dt>
          <dd className="mono">{sample?.queueLostEvents ?? '—'}</dd>
        </div>
        <div>
          <dt>{t('persistenceLost')}</dt>
          <dd className="mono">{sample?.persistenceLostBuckets ?? '—'}</dd>
        </div>
        <div>
          <dt>{t('update')}</dt>
          <dd className="mono">
            {observed > 0 ? clock.format(observed) : '—'}
          </dd>
        </div>
      </dl>
    </section>
  );
}

export function DashboardProtection() {
  const { t } = useTranslation();
  const [expanded, setExpanded] = useState(false);
  const firewall = useFirewall(expanded);
  const activity = useSecurityActivity(expanded);
  return (
    <details
      className="service-details overview-status dashboard-protection"
      onToggle={(event) => setExpanded(event.currentTarget.open)}
    >
      <summary>{t('security')}</summary>
      {expanded && (
        <>
          {(firewall.isError || activity.isError) && (
            <p role="status">{t('unavailable')}</p>
          )}
          <dl className="details">
            <div>
              <dt>{t('managedRules')}</dt>
              <dd className="mono">
                {firewall.data?.status === 'ready'
                  ? firewall.data.rules.length
                  : '—'}
              </dd>
            </div>
            <div>
              <dt>{t('recentSecurity')}</dt>
              <dd className="mono">{activity.data?.events.length ?? '—'}</dd>
            </div>
          </dl>
          {firewall.data?.status === 'policy-restricted' && (
            <p>{t('firewallPolicyRestricted')}</p>
          )}
          <nav className="related-pages" aria-label={t('security')}>
            <Link to="/firewall">{t('firewall')}</Link>
            <Link to="/security">{t('recentSecurity')}</Link>
          </nav>
        </>
      )}
    </details>
  );
}
