import { useId } from 'react';
import { create } from 'zustand';
import { z } from 'zod';

const counter = z.number().int().nonnegative();
const useCounter = create<{ value: number; increment: () => void }>((set) => ({
  value: 0,
  increment: () => set(({ value }) => ({ value: counter.parse(value + 1) })),
}));

export function Probe() {
  const id = useId();
  const { value, increment } = useCounter();
  return (
    <main className="p-4" aria-labelledby={id}>
      <h1 id={id}>WireVanta compatibility probe</h1>
      <button onClick={increment}>Count {value}</button>
    </main>
  );
}
