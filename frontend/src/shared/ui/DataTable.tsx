import {
  getCoreRowModel,
  useReactTable,
  type ColumnDef,
  type ColumnDefTemplate,
  type RowData,
} from '@tanstack/react-table';

declare module '@tanstack/react-table' {
  // The generic parameters must match TanStack's published ColumnMeta declaration.
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  interface ColumnMeta<TData extends RowData, TValue> {
    numeric?: boolean;
  }
}

// flexRender mounts a template function as a component type. Pages define columns inline, so every
// live refresh would be a new type: cells would be recreated and keyboard focus would be lost.
// Templates are plain functions without hooks here, so they are called instead.
function renderTemplate<TContext extends object>(
  template: ColumnDefTemplate<TContext> | undefined,
  context: TContext,
) {
  return typeof template === 'function' ? template(context) : template;
}

export function DataTable<T>({
  data,
  columns,
  label,
  getRowId,
}: {
  data: T[];
  columns: ColumnDef<T>[];
  label: string;
  getRowId?: (row: T) => string;
}) {
  'use no memo';
  const table = useReactTable({
    data,
    columns,
    getRowId,
    getCoreRowModel: getCoreRowModel(),
  });
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={label}>
      <table className="data-table">
        <thead>
          {table.getHeaderGroups().map((group) => (
            <tr key={group.id}>
              {group.headers.map((header) => (
                <th
                  scope="col"
                  key={header.id}
                  data-numeric={header.column.columnDef.meta?.numeric}
                >
                  {renderTemplate(
                    header.column.columnDef.header,
                    header.getContext(),
                  )}
                </th>
              ))}
            </tr>
          ))}
        </thead>
        <tbody>
          {table.getRowModel().rows.map((row) => (
            <tr key={row.id}>
              {row.getVisibleCells().map((cell) => (
                <td
                  key={cell.id}
                  data-numeric={cell.column.columnDef.meta?.numeric}
                >
                  {renderTemplate(
                    cell.column.columnDef.cell,
                    cell.getContext(),
                  )}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
