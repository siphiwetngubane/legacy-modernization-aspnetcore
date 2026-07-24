import { useEffect, useState } from 'react';
import { inventoryApi } from '../api/inventory';
import type { StockItemResponse } from '../types';

/**
 * Availability is composed in the browser: Catalog owns the product, Inventory
 * owns the stock, and neither reaches into the other's database. A production
 * storefront would put a read-model or BFF in front of this to save the extra
 * round trip; the trade-off is deliberate and visible here.
 */
export function StockGauge({ sku, showNumbers = true }: { sku: string; showNumbers?: boolean }) {
  const [stock, setStock] = useState<StockItemResponse | null>(null);
  const [missing, setMissing] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    inventoryApi
      .getStock(sku, controller.signal)
      .then((result) => {
        if (active) setStock(result);
      })
      .catch(() => {
        if (active) setMissing(true);
      });

    return () => {
      active = false;
      controller.abort();
    };
  }, [sku]);

  if (missing) {
    return (
      <div className="gauge">
        <span className="gauge__label">
          <span>Stock</span>
          <span>not tracked</span>
        </span>
        <div className="gauge__track" />
      </div>
    );
  }

  if (!stock) {
    return <div className="skeleton" style={{ height: '1.6rem', width: '6.5rem' }} />;
  }

  const ceiling = Math.max(stock.quantityOnHand, stock.reorderThreshold * 3, 1);
  const percent = Math.min(100, Math.round((stock.quantityAvailable / ceiling) * 100));

  const state =
    stock.quantityAvailable <= 0 ? 'out' : stock.isBelowReorderThreshold ? 'low' : 'ok';

  const label =
    state === 'out' ? 'Out of stock' : state === 'low' ? 'Low stock' : 'In stock';

  return (
    <div className="gauge">
      <span className="gauge__label">
        <span>{label}</span>
        {showNumbers && <span>{stock.quantityAvailable}</span>}
      </span>
      <div className="gauge__track">
        <div
          className={`gauge__fill${state === 'low' ? ' gauge__fill--low' : ''}${
            state === 'out' ? ' gauge__fill--out' : ''
          }`}
          style={{ width: `${state === 'out' ? 100 : Math.max(percent, 6)}%` }}
        />
      </div>
    </div>
  );
}
