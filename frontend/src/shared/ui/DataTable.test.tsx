import { act, cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { DataTable } from './DataTable';

type Row = { id: string; bytes: number };

// Pages pass new inline column definitions on every render, as below.
function Live({ rows }: { rows: Row[] }) {
  return (
    <DataTable<Row>
      data={rows}
      label="live"
      getRowId={(row) => row.id}
      columns={[
        {
          id: 'name',
          header: () => <button type="button">sort</button>,
          cell: ({ row }) => <button type="button">{row.original.id}</button>,
        },
        { accessorKey: 'bytes', header: 'bytes' },
      ]}
    />
  );
}

describe('live table refresh', () => {
  afterEach(cleanup);

  it.each(['a', 'b', 'sort'])(
    'keeps keyboard focus on "%s" while values change',
    (name) => {
      const view = render(
        <Live
          rows={[
            { id: 'a', bytes: 1 },
            { id: 'b', bytes: 2 },
          ]}
        />,
      );
      const button = screen.getByRole('button', { name });
      act(() => button.focus());
      for (let bytes = 10; bytes < 13; bytes++) {
        view.rerender(
          <Live
            rows={[
              { id: 'a', bytes },
              { id: 'b', bytes: bytes * 100 },
            ]}
          />,
        );
        expect(screen.getByText(String(bytes * 100))).toBeTruthy();
        expect(screen.getByRole('button', { name })).toBe(button);
        expect(document.activeElement).toBe(button);
      }
    },
  );

  it('keeps focus on the same row when another row is inserted above it', () => {
    const view = render(<Live rows={[{ id: 'b', bytes: 2 }]} />);
    const button = screen.getByRole('button', { name: 'b' });
    act(() => button.focus());
    view.rerender(
      <Live
        rows={[
          { id: 'a', bytes: 1 },
          { id: 'b', bytes: 2 },
        ]}
      />,
    );
    expect(document.activeElement).toBe(button);
    expect(button.textContent).toBe('b');
  });
});
