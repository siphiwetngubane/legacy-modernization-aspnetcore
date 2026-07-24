import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import type { ProductResponse } from '../types';

export interface SheetLine {
  productId: string;
  sku: string;
  name: string;
  unitPrice: number;
  quantity: number;
}

interface SheetState {
  lines: SheetLine[];
  count: number;
  total: number;
  add: (product: ProductResponse, quantity: number) => void;
  setQuantity: (productId: string, quantity: number) => void;
  remove: (productId: string) => void;
  clear: () => void;
}

const STORAGE_KEY = 'arngren.sheet';
const SheetContext = createContext<SheetState | null>(null);

function readStored(): SheetLine[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as SheetLine[]) : [];
  } catch {
    return [];
  }
}

/**
 * The order sheet lives in the browser until it is submitted. Ordering only
 * hears about it once, as a single command, which keeps the write path simple.
 */
export function SheetProvider({ children }: { children: ReactNode }) {
  const [lines, setLines] = useState<SheetLine[]>(() => readStored());

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(lines));
  }, [lines]);

  const add = useCallback((product: ProductResponse, quantity: number) => {
    setLines((current) => {
      const existing = current.find((line) => line.productId === product.id);
      if (existing) {
        return current.map((line) =>
          line.productId === product.id
            ? { ...line, quantity: Math.min(999, line.quantity + quantity) }
            : line,
        );
      }
      return [
        ...current,
        {
          productId: product.id,
          sku: product.sku,
          name: product.name,
          unitPrice: product.price,
          quantity,
        },
      ];
    });
  }, []);

  const setQuantity = useCallback((productId: string, quantity: number) => {
    setLines((current) =>
      quantity <= 0
        ? current.filter((line) => line.productId !== productId)
        : current.map((line) =>
            line.productId === productId ? { ...line, quantity: Math.min(999, quantity) } : line,
          ),
    );
  }, []);

  const remove = useCallback((productId: string) => {
    setLines((current) => current.filter((line) => line.productId !== productId));
  }, []);

  const clear = useCallback(() => setLines([]), []);

  const value = useMemo<SheetState>(() => {
    const count = lines.reduce((sum, line) => sum + line.quantity, 0);
    const total = lines.reduce((sum, line) => sum + line.quantity * line.unitPrice, 0);
    return { lines, count, total, add, setQuantity, remove, clear };
  }, [lines, add, setQuantity, remove, clear]);

  return <SheetContext.Provider value={value}>{children}</SheetContext.Provider>;
}

export function useSheet(): SheetState {
  const context = useContext(SheetContext);
  if (!context) throw new Error('useSheet must be used inside SheetProvider.');
  return context;
}
