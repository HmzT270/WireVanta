import { CircleAlert, Clock3, ListMinus, Radio, Search } from 'lucide-react';
import type { ReactNode } from 'react';

const indicators = {
  empty: ListMinus,
  filtered: Search,
  loading: Clock3,
  unavailable: Radio,
  warning: CircleAlert,
  error: CircleAlert,
};

export function StatusNotice({
  kind,
  title,
  children,
}: {
  kind: keyof typeof indicators;
  title: string;
  children?: ReactNode;
}) {
  const Icon = indicators[kind];
  return (
    <div
      className="status-notice"
      data-kind={kind}
      role={kind === 'error' ? 'alert' : 'status'}
    >
      <Icon size={17} aria-hidden="true" />
      <div>
        <strong>{title}</strong>
        {children && <p>{children}</p>}
      </div>
    </div>
  );
}
