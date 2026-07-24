import { Fragment, useState } from 'react';
import { ApiError } from '../api/client';
import { inventoryApi } from '../api/inventory';
import { useAsync } from '../hooks/useAsync';
import { dateTime } from '../lib/format';
import { EmptyState } from '../components/EmptyState';
import { ErrorNotice } from '../components/ErrorNotice';
import { Loading } from '../components/Loading';
import { Pagination } from '../components/Pagination';
import type { StockMovementResponse } from '../types';

export function StockPage() {
  const [sku, setSku] = useState('');
  const [lowOnly, setLowOnly] = useState(false);
  const [page, setPage] = useState(1);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  const [selected, setSelected] = useState<string | null>(null);
  const [movements, setMovements] = useState<StockMovementResponse[] | null>(null);

  const [delta, setDelta] = useState(1);
  const [reason, setReason] = useState('Goods received');
  const [reference, setReference] = useState('');

  const stock = useAsync(
    (signal) =>
      inventoryApi.listStock(
        { sku: sku || undefined, onlyBelowThreshold: lowOnly, page, pageSize: 20 },
        signal,
      ),
    [sku, lowOnly, page],
  );

  const openMovements = async (targetSku: string) => {
    if (selected === targetSku) {
      setSelected(null);
      setMovements(null);
      return;
    }
    setSelected(targetSku);
    setMovements(null);
    try {
      setMovements(await inventoryApi.getMovements(targetSku));
    } catch (caught) {
      setError(caught instanceof ApiError ? caught : new ApiError(0, 'Failed', String(caught)));
    }
  };

  const applyAdjustment = async (targetSku: string) => {
    setBusy(true);
    setError(null);
    try {
      await inventoryApi.adjust(targetSku, delta, reason, reference || undefined);
      stock.reload();
      if (selected === targetSku) setMovements(await inventoryApi.getMovements(targetSku));
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught
          : new ApiError(0, 'The adjustment failed', String(caught)),
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">Warehouse</span>
        <h1>Stock positions</h1>
        <p className="pagehead__sub">
          On hand is what sits on the shelf. Reserved is held against orders that have not shipped.
          Only what is available can be promised to a customer.
        </p>
      </div>

      <div className="toolbar">
        <label className="field toolbar__search">
          <span className="field__label">SKU</span>
          <input
            className="input input--mono"
            value={sku}
            placeholder="ARN-"
            onChange={(event) => {
              setSku(event.target.value.toUpperCase());
              setPage(1);
            }}
          />
        </label>
        <label className="checkbox">
          <input
            type="checkbox"
            checked={lowOnly}
            onChange={(event) => {
              setLowOnly(event.target.checked);
              setPage(1);
            }}
          />
          At or below reorder point
        </label>
        <button
          type="button"
          className="btn btn--sm btn--ghost"
          style={{ marginBottom: '0.1rem' }}
          onClick={stock.reload}
        >
          Refresh
        </button>
      </div>

      {error && <ErrorNotice error={error} />}
      {stock.error && <ErrorNotice error={stock.error} onRetry={stock.reload} />}
      {stock.loading && !stock.data && <Loading />}

      {stock.data && stock.data.items.length === 0 && (
        <EmptyState
          title="No stock records match"
          body="Clear the filters, or add a product in the catalogue — Inventory opens a record for every new SKU."
        />
      )}

      {stock.data && stock.data.items.length > 0 && (
        <>
          <div className="panel" style={{ marginBottom: '1rem' }}>
            <div className="panel__head">
              <span className="eyebrow">Adjustment to apply</span>
              <span className="muted mono">used by the Adjust button on each row</span>
            </div>
            <div className="panel__body">
              <div className="row" style={{ alignItems: 'flex-end' }}>
                <label className="field" style={{ marginBottom: 0, width: '7rem' }}>
                  <span className="field__label">Change</span>
                  <input
                    className="input input--mono"
                    type="number"
                    value={delta}
                    onChange={(event) => setDelta(Number(event.target.value) || 0)}
                  />
                </label>
                <label className="field grow" style={{ marginBottom: 0 }}>
                  <span className="field__label">Reason</span>
                  <input
                    className="input"
                    value={reason}
                    onChange={(event) => setReason(event.target.value)}
                  />
                </label>
                <label className="field" style={{ marginBottom: 0, width: '11rem' }}>
                  <span className="field__label">Reference</span>
                  <input
                    className="input input--mono"
                    value={reference}
                    placeholder="PO-2026-0142"
                    onChange={(event) => setReference(event.target.value)}
                  />
                </label>
              </div>
            </div>
          </div>

          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th>SKU</th>
                  <th className="num">On hand</th>
                  <th className="num">Reserved</th>
                  <th className="num">Available</th>
                  <th className="num">Reorder at</th>
                  <th>Last change</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {stock.data.items.map((item) => (
                  <Fragment key={item.id}>
                    <tr>
                      <td className="mono">
                        {item.sku}
                        {item.isBelowReorderThreshold && (
                          <span className="pill pill--wait" style={{ marginLeft: '0.5rem' }}>
                            Low
                          </span>
                        )}
                      </td>
                      <td className="num">{item.quantityOnHand}</td>
                      <td className="num">{item.quantityReserved}</td>
                      <td className="num">
                        <strong>{item.quantityAvailable}</strong>
                      </td>
                      <td className="num">{item.reorderThreshold}</td>
                      <td className="mono muted">{dateTime(item.updatedAtUtc)}</td>
                      <td className="num">
                        <span className="row" style={{ justifyContent: 'flex-end', gap: '0.4rem' }}>
                          <button
                            type="button"
                            className="btn btn--sm"
                            disabled={busy || delta === 0}
                            onClick={() => applyAdjustment(item.sku)}
                          >
                            Adjust
                          </button>
                          <button
                            type="button"
                            className="btn btn--sm btn--ghost"
                            onClick={() => openMovements(item.sku)}
                          >
                            {selected === item.sku ? 'Hide' : 'History'}
                          </button>
                        </span>
                      </td>
                    </tr>
                    {selected === item.sku && (
                      <tr>
                        <td colSpan={7} style={{ background: 'var(--paper)' }}>
                          {!movements && <Loading rows={2} height="1.6rem" />}
                          {movements && movements.length === 0 && (
                            <span className="muted mono">No movements recorded.</span>
                          )}
                          {movements && movements.length > 0 && (
                            <table className="data">
                              <thead>
                                <tr>
                                  <th>When</th>
                                  <th className="num">Change</th>
                                  <th>Reason</th>
                                  <th>Reference</th>
                                </tr>
                              </thead>
                              <tbody>
                                {movements.map((movement) => (
                                  <tr key={movement.id}>
                                    <td className="mono">{dateTime(movement.occurredAtUtc)}</td>
                                    <td className="num">
                                      {movement.quantityDelta > 0 ? '+' : ''}
                                      {movement.quantityDelta}
                                    </td>
                                    <td>{movement.reason}</td>
                                    <td className="mono muted">{movement.reference ?? '—'}</td>
                                  </tr>
                                ))}
                              </tbody>
                            </table>
                          )}
                        </td>
                      </tr>
                    )}
                  </Fragment>
                ))}
              </tbody>
            </table>
          </div>

          <Pagination
            page={stock.data.page}
            totalPages={stock.data.totalPages}
            totalCount={stock.data.totalCount}
            noun="stock records"
            onChange={setPage}
          />
        </>
      )}
    </>
  );
}
