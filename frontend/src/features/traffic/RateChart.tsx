import { LineChart } from 'echarts/charts';
import { GridComponent } from 'echarts/components';
import {
  init,
  use as registerComponents,
  type EChartsType,
} from 'echarts/core';
import { SVGRenderer } from 'echarts/renderers';
import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatBytes, type Point } from './telemetry';

registerComponents([LineChart, GridComponent, SVGRenderer]);

export default function RateChart({
  points,
  rate = true,
  label,
  latency = false,
}: {
  points: Point[];
  rate?: boolean;
  label?: string;
  latency?: boolean;
}) {
  const { t, i18n } = useTranslation();
  const [theme, readTheme] = useState(
    () => document.documentElement.dataset.theme,
  );
  const element = useRef<HTMLDivElement>(null);
  const chart = useRef<EChartsType>(null);

  useEffect(() => {
    if (!element.current) return;
    const instance = init(element.current, undefined, { renderer: 'svg' });
    chart.current = instance;
    const observer = new ResizeObserver(() => instance.resize());
    observer.observe(element.current);
    const themeObserver = new MutationObserver(() =>
      readTheme(document.documentElement.dataset.theme),
    );
    themeObserver.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-theme'],
    });
    readTheme(document.documentElement.dataset.theme);
    return () => {
      observer.disconnect();
      themeObserver.disconnect();
      instance.dispose();
      chart.current = null;
    };
  }, []);

  useEffect(() => {
    const style = getComputedStyle(document.documentElement);
    const accent = style.getPropertyValue('--accent').trim();
    const muted = style.getPropertyValue('--muted').trim();
    const line = style.getPropertyValue('--line').trim();
    const number = new Intl.NumberFormat(i18n.language, {
      maximumFractionDigits: 1,
    });
    const clock = new Intl.DateTimeFormat(
      i18n.language,
      rate
        ? { hour: '2-digit', minute: '2-digit', second: '2-digit' }
        : {
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit',
            timeZone: 'UTC',
          },
    );
    chart.current?.setOption({
      animation: false,
      grid: { left: 94, right: 20, top: 16, bottom: 30 },
      xAxis: {
        type: 'time',
        axisLabel: {
          color: muted,
          formatter: (value: number) => clock.format(value),
        },
        splitLine: { show: false },
      },
      yAxis: {
        type: 'value',
        min: 0,
        axisLabel: {
          color: muted,
          formatter: (value: number) =>
            latency
              ? `${number.format(value)} ms`
              : formatBytes(value, i18n.language, rate),
        },
        splitLine: { lineStyle: { color: line } },
      },
      series: [
        {
          name: t(latency ? 'roundTrip' : 'download'),
          type: 'line',
          showSymbol: !rate,
          symbolSize: 5,
          connectNulls: false,
          data: points.map((p) => [p.at, p.down]),
          lineStyle: { color: accent, width: 2 },
        },
        ...(!latency
          ? [
              {
                name: t('upload'),
                type: 'line' as const,
                showSymbol: !rate,
                symbolSize: 5,
                connectNulls: false,
                data: points.map((p) => [p.at, p.up]),
                lineStyle: { color: muted, width: 2, type: 'dashed' as const },
              },
            ]
          : []),
      ],
    });
  }, [points, theme, t, i18n.language, rate, latency]);

  return (
    <div
      className="rate-chart"
      role="img"
      aria-label={label ?? t('rateChart')}
      ref={element}
    />
  );
}
