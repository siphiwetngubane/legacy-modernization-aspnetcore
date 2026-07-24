import type { OrderStatus } from '../types';

const LOOK: Record<OrderStatus, { className: string; label: string }> = {
  AwaitingStock: { className: 'pill pill--wait', label: 'Awaiting stock' },
  Confirmed: { className: 'pill pill--ok', label: 'Confirmed' },
  Despatched: { className: 'pill pill--ok', label: 'Despatched' },
  Rejected: { className: 'pill pill--bad', label: 'Rejected' },
  Cancelled: { className: 'pill pill--neutral', label: 'Cancelled' },
};

export function StatusPill({ status }: { status: OrderStatus }) {
  const look = LOOK[status] ?? { className: 'pill pill--neutral', label: status };
  return <span className={look.className}>{look.label}</span>;
}
