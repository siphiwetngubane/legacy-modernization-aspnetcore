import { dateTime, timeOnly } from '../lib/format';
import type { OrderResponse } from '../types';

type StageState = 'done' | 'active' | 'failed' | 'pending';

interface Stage {
  index: string;
  title: string;
  state: StageState;
  event: string;
  meta: string;
}

function describe(order: OrderResponse, waitingSeconds: number | null): Stage[] {
  const { status } = order;

  const settled = status === 'Confirmed' || status === 'Despatched';
  const rejected = status === 'Rejected';
  const cancelled = status === 'Cancelled';
  const waiting = status === 'AwaitingStock';

  const reservation: Stage = {
    index: '02',
    title: 'Stock reserved',
    state: settled ? 'done' : rejected ? 'failed' : waiting ? 'active' : 'pending',
    event: rejected ? 'StockReservationFailed' : 'StockReserved',
    meta: settled
      ? `Inventory held every line at ${timeOnly(order.updatedAtUtc)}.`
      : rejected
        ? (order.statusReason ?? 'Inventory could not hold the requested quantity.')
        : waiting
          ? `Inventory is checking availability${
              waitingSeconds !== null ? ` · ${waitingSeconds.toFixed(1)}s` : ''
            }`
          : 'Skipped — the order was cancelled first.',
  };

  const outcome: Stage = {
    index: '03',
    title: cancelled
      ? 'Cancelled'
      : rejected
        ? 'Rejected'
        : status === 'Despatched'
          ? 'Despatched'
          : 'Confirmed',
    state: settled ? 'done' : rejected || cancelled ? 'failed' : 'pending',
    event: cancelled ? 'OrderCancelled' : rejected ? 'StockReservationFailed' : 'StockReserved',
    meta: settled
      ? `Ordering updated the order at ${timeOnly(order.updatedAtUtc)}.`
      : cancelled
        ? `Reserved stock was released back to Inventory. ${order.statusReason ?? ''}`.trim()
        : rejected
          ? 'No stock was held, so nothing needed releasing.'
          : 'Waiting on the reservation result.',
  };

  return [
    {
      index: '01',
      title: 'Order placed',
      state: 'done',
      event: 'OrderPlaced',
      meta: `Ordering saved the order and published the event at ${timeOnly(order.createdAtUtc)}.`,
    },
    reservation,
    outcome,
  ];
}

/**
 * Placing an order is not a single transaction. Ordering accepts it, Inventory
 * reserves stock in response to an event, and Ordering settles the result. This
 * makes that sequence legible instead of hiding it behind a spinner — including
 * the name of the integration event that carries each hand-off.
 */
export function SagaTracker({
  order,
  waitingSeconds,
}: {
  order: OrderResponse;
  waitingSeconds: number | null;
}) {
  const stages = describe(order, waitingSeconds);
  const live = order.status === 'AwaitingStock';

  return (
    <section className="saga" aria-live="polite">
      <header className="saga__head">
        <span className="eyebrow">Order settlement</span>
        <span className="mono muted">
          {live ? 'settling — refreshing every 1.5s' : `settled ${dateTime(order.updatedAtUtc)}`}
        </span>
      </header>

      <div className="saga__stages">
        {stages.map((stage) => (
          <div key={stage.index} className={`saga__stage saga__stage--${stage.state}`}>
            <div className="saga__index">{stage.index}</div>
            <h3 className="saga__title">{stage.title}</h3>
            <p className="saga__meta">{stage.meta}</p>
            <span className="saga__event">{stage.event}</span>
            <div className="saga__bar" />
          </div>
        ))}
      </div>
    </section>
  );
}
