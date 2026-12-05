import { useState, type ReactElement } from 'react';

export function Tooltip({
  label,
  children,
}: {
  label: string;
  children: ReactElement;
}) {
  const [dismissed, setDismissed] = useState(false);
  return (
    <span
      className="tooltip-anchor"
      data-dismissed={dismissed}
      onPointerEnter={() => setDismissed(false)}
      onFocus={() => setDismissed(false)}
      onKeyDown={(event) => {
        if (event.key === 'Escape') setDismissed(true);
      }}
    >
      {children}
      <span className="tooltip" aria-hidden="true">
        {label}
      </span>
    </span>
  );
}
