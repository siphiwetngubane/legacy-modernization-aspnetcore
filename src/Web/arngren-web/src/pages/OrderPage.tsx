import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError } from '../api/client';
import { orderingApi } from '../api/ordering';
import { useAuth } from '../auth/AuthContext';
import { dateTime, money, shortId } from '../lib/format';
import { ErrorNotice } from '../components/ErrorNotice';
import { Loading } from '../components/Loading';
import { SagaTracker } from '../components/SagaTracker';
import { StatusPill } from '../components/StatusPill';
import type { OrderResponse } from '../types';

const POLL_INTERVAL_MS = 1500;
const POLL_CEILING_MS = 45_000;

export function OrderPage() {
  const { id = '' } = useParams<{ id: string }>();
  const { hasRole } = useAuth();

  const [order, setOrder] = useState<OrderResponse | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [loading, setLoading] = useState(true);
  const [waitingSeconds, setWaitingSeconds] = useState<number | null>(null);
  const [busy, setBusy] = useState(false);

  const startedAt = useRef<number>(Date.now());

  /**
   * The order settles asynchronously, so the page follows it: poll while the
   * status is AwaitingStock, then stop as soon as Inventory has replied.
   */
  useEffect(() => {
    if (!id) return;

    let active = true;
    let timer: number | undefined;
    startedAt.current = Date.now();

    const tick = async () => {
      try {
        const result = await orderingApi.get(id);
        if (!active) return;

        setOrder(result);
        setLoading(false);

        const stillWaiting = result.status === 'AwaitingStock';
        const withinWindow = Date.now() - startedAt.current < POLL_CEILING_MS;

        if (stillWaiting && withinWindow) {
          timer = window.setTimeout(tick, POLL_INTERVAL_MS);
        } else {
          setWaitingSeconds(null);
        }
      } catch (caught) {
        if (!active) return;
        setError(
          caught instanceof ApiError
            ? caught
            : new ApiError(0, 'Could not load the order', String(caught)),
        );
        setLoading(false);
      }
    };

    void tick();

    return () => {
      active = false;
      if (timer) window.clearTimeout(timer);
    };
  }, [id]);

  // A separate, cheap ticker drives the elapsed counter in the tracker.
  useEffect(() => {
    if (order?.status !== 'AwaitingStock') {
      setWaitingSeconds(null);
      return;
    }

    const timer = window.setInterval(() => {
      setWaitingSeconds((Date.now() - startedAt.current) / 1000);
    }, 100);

    return () => window.clearInterval(timer);
  }, [order?.status]);

  const runAction = useCallback(async (action: () => Promise<OrderResponse>) => {
    setBusy(true);
    setError(null);
    try {
      setOrder(await action());
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught
          : new ApiError(0, 'The action failed', String(caught)),
      );
    } finally {
      setBusy(false);
    }
  }, []);

  if (loading && !order) return <Loading rows={3} height="7rem" />;
  if (error && !order) return <ErrorNotice error={error} />;
  if (!order) return null;

  const cancellable = order.status === 'AwaitingStock' || order.status === 'Confirmed';

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">
          <Link to="/orders">My orders</Link> / {shortId(order.id)}
        </span>
        <div className="spread">
          <h1>Order {shortId(order.id)}</h1>
          <StatusPill status={order.status} />
        </div>
      </div>

      {error && <ErrorNotice error={error} />}

      <SagaTracker order={order} waitingSeconds={waitingSeconds} />

      {order.status === 'Rejected' && order.statusReason && (
        <div className="notice notice--error">
          <div className="notice__title">The warehouse could not hold this order</div>
          <div className="notice__body">{order.statusReason}</div>
        </div>
      )}

      <div className="split">
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th>SKU</th>
                <th>Product</th>
                <th className="num">Unit</th>
                <th className="num">Qty</th>
                <th className="num">Line total</th>
              </tr>
            </thead>
            <tbody>
              {order.items.map((line) => (
                <tr key={line.productId}>
                  <td className="mono">{line.sku}</td>
                  <td>
                    <Link to={`/catalogue/${line.productId}`}>{line.productName}</Link>
                  </td>
                  <td className="num">{money(line.unitPrice)}</td>
                  <td className="num">{line.quantity}</td>
                  <td className="num">{money(line.lineTotal)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="panel">
          <div className="panel__body">
            <dl className="spec">
              <dt>Total</dt>
              <dd>
                <span className="price">
                  <span className="price__unit">kr</span>
                  {money(order.totalAmount)}
                </span>
              </dd>
              <dt>Placed</dt>
              <dd>{dateTime(order.createdAtUtc)}</dd>
              <dt>Updated</dt>
              <dd>{dateTime(order.updatedAtUtc)}</dd>
              <dt>Deliver to</dt>
              <dd>{order.shippingAddress}</dd>
              <dt>Order ID</dt>
              <dd className="mono">{order.id}</dd>
            </dl>

            <div className="row" style={{ marginTop: '1rem' }}>
              {cancellable && (
                <button
                  type="button"
                  className="btn btn--sm btn--danger"
                  disabled={busy}
                  onClick={() =>
                    runAction(() => orderingApi.cancel(order.id, 'Cancelled by customer'))
                  }
                >
                  Cancel order
                </button>
              )}
              {hasRole('Staff', 'Admin') && order.status === 'Confirmed' && (
                <button
                  type="button"
                  className="btn btn--sm"
                  disabled={busy}
                  onClick={() => runAction(() => orderingApi.despatch(order.id))}
                >
                  Mark despatched
                </button>
              )}
            </div>
          </div>
        </div>
      </div>
    </>
  );
}
