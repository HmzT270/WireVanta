import { LineChart } from 'echarts/charts';
import { GridComponent, TooltipComponent } from 'echarts/components';
import {
  init,
  use as registerComponents,
  type EChartsType,
} from 'echarts/core';
import { SVGRenderer } from 'echarts/renderers';
import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatBytes, type Point } from './telemetry';

registerComponents([LineChart, GridComponent, TooltipComponent, SVGRenderer]);

// The live rate chart updates every second. ECharts measures every axis label string with
// canvas measureText, and the renderer keeps native caches for each distinct string. Absolute
// clock labels produce new strings every second and grow renderer memory without bound over
// hours, so the live axis is relative to the newest sample: fixed tick steps keep the label set
// bounded. The tooltip still shows the absolute time of the hovered sample.
const relativeSteps = [5, 10, 15, 30, 60, 120, 180, 300] as const;

export function relativeAxis(spanSeconds: number, ticks: number) {
  const span = spanSeconds > 0 ? spanSeconds : 30;
  const target = span / Math.max(2, ticks);
  const interval =
    relativeSteps.find((step) => step >= target) ?? relativeSteps.at(-1)!;
  return { min: -Math.ceil(span / interval) * interval, max: 0, interval };
}

export function relativeLabel(
  seconds: number,
  format: Intl.RelativeTimeFormat,
) {
  const ago = Math.round(seconds);
  return ago !== 0 && ago % 60 === 0
    ? format.format(ago / 60, 'minute')
    : format.format(ago, 'second');
}

// Labels show whole bytes and at most one decimal for latency. Ticks closer than that
// precision round to the same text, so an idle chart would repeat "0 B/s" and "1 B/s".
export function valueAxis(latency: boolean) {
  return {
    type: 'value' as const,
    min: 0,
    splitNumber: 4,
    minInterval: latency ? 0.1 : 1,
  };
}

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
  const [ticks, setTicks] = useState(3);
  const element = useRef<HTMLDivElement>(null);
  const chart = useRef<EChartsType>(null);

  useEffect(() => {
    if (!element.current) return;
    const instance = init(element.current, undefined, { renderer: 'svg' });
    chart.current = instance;
    const observer = new ResizeObserver(([size]) => {
      const width = size.contentRect.width;
      setTicks(Math.min(8, Math.max(2, Math.floor(width / 125))));
      instance.resize();
    });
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
    const download = style.getPropertyValue('--chart-download').trim();
    const upload = style.getPropertyValue('--chart-upload').trim();
    const muted = style.getPropertyValue('--muted').trim();
    const line = style.getPropertyValue('--line').trim();
    const number = new Intl.NumberFormat(i18n.language, {
      maximumFractionDigits: 1,
    });
    const clock = new Intl.DateTimeFormat(
      i18n.language,
      rate || latency
        ? {
            hour: '2-digit',
            minute: '2-digit',
            ...(rate ? { second: '2-digit' } : {}),
          }
        : {
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit',
            timeZone: 'UTC',
          },
    );
    const detailClock = new Intl.DateTimeFormat(i18n.language, {
      dateStyle: 'medium',
      timeStyle: 'medium',
      ...(!rate && !latency ? { timeZone: 'UTC' } : {}),
    });
    const valueText = (value: number) =>
      latency
        ? `${number.format(value)} ms`
        : formatBytes(value, i18n.language, rate);
    const start = points[0]?.at;
    const end = points.at(-1)?.at;
    const padding = rate ? 30_000 : latency ? 60_000 : 900_000;
    const single = start !== undefined && start === end;
    const live = rate && end !== undefined;
    const relative = new Intl.RelativeTimeFormat(i18n.language, {
      numeric: 'auto',
      style: 'narrow',
    });
    const at = (value: number) => (live ? end + value * 1000 : value);
    const x = (value: number) => (live ? (value - end) / 1000 : value);
    chart.current?.setOption({
      animation: false,
      useUTC: !rate && !latency,
      grid: { left: 76, right: 12, top: 12, bottom: 27 },
      tooltip: {
        trigger: 'axis',
        renderMode: 'richText',
        confine: true,
        axisPointer: {
          label: {
            formatter: ({ value }: { value: number | string }) =>
              detailClock.format(at(Number(value))),
          },
        },
        valueFormatter: (value: unknown) =>
          typeof value === 'number' ? valueText(value) : '—',
      },
      xAxis: live
        ? {
            type: 'value',
            ...relativeAxis((end - start!) / 1000, ticks),
            axisLabel: {
              color: muted,
              hideOverlap: true,
              formatter: (value: number) => relativeLabel(value, relative),
            },
            splitLine: { show: false },
          }
        : {
            type: 'time',
            min: single ? start - padding : (start ?? 'dataMin'),
            max: single ? start + padding : (end ?? 'dataMax'),
            splitNumber: ticks,
            axisLabel: {
              color: muted,
              hideOverlap: true,
              formatter: (value: number) => clock.format(value),
            },
            splitLine: { show: false },
          },
      yAxis: {
        ...valueAxis(latency),
        axisLabel: {
          color: muted,
          formatter: valueText,
        },
        splitLine: { lineStyle: { color: line } },
      },
      series: [
        {
          name: t(latency ? 'roundTrip' : 'download'),
          type: 'line',
          showSymbol:
            !rate || points.filter((point) => point.down !== null).length === 1,
          symbol: 'circle',
          symbolSize: 6,
          connectNulls: false,
          data: points.map((p) => [x(p.at), p.down]),
          lineStyle: { color: download, width: 2 },
          itemStyle: { color: download },
        },
        ...(!latency
          ? [
              {
                name: t('upload'),
                type: 'line' as const,
                showSymbol:
                  !rate ||
                  points.filter((point) => point.up !== null).length === 1,
                symbol: 'circle',
                symbolSize: 6,
                connectNulls: false,
                data: points.map((p) => [x(p.at), p.up]),
                lineStyle: { color: upload, width: 2, type: 'dashed' as const },
                itemStyle: { color: upload },
              },
            ]
          : []),
      ],
    });
  }, [points, theme, t, i18n.language, rate, latency, ticks]);

  return (
    <div
      className="rate-chart"
      role="img"
      aria-label={label ?? t('rateChart')}
      ref={element}
    />
  );
}
