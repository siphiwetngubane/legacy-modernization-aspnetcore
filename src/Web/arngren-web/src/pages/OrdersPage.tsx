import { useState } from 'react';
import { Link } from 'react-router-dom';
import { orderingApi } from '../api/ordering';
import { useAuth } from '../auth/AuthContext';
import { useAsync } from '../hooks/useAsync';
import { dateTime, money, shortId } from '../lib/format';
import { EmptyState } from '../components/EmptyState';
import { ErrorNotice } from '../components/ErrorNotice';
import { Loading } from '../components/Loading';
import { Pagination } from '../components/Pagination';
import { StatusPill } from '../components/StatusPill';
import type { OrderStatus } from '../types';

const STATUSES: OrderStatus[] = [
  'AwaitingStock',
  'Confirmed',
  'Despatched',
  'Rejected',
  'Cancelled',
];

export function OrdersPage() {
  const { hasRole } = useAuth();
  const [status, setStatus] = useState<'' | OrderStatus>('');
  const [page, setPage] = useState(1);

  const orders = useAsync(
    (signal) => orderingApi.list({ status: status || undefined, page, pageSize: 20 }, signal),
    [status, page],
  );

  const everyone = hasRole('Admin');

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">Orders</span>
        <h1>{everyone ? 'All orders' : 'My orders'}</h1>
        <p className="pagehead__sub">
          {everyone
            ? 'Administrators see every order on the platform.'
            : 'Orders you have placed, newest first.'}
        </p>
      </div>

      <div className="toolbar">
        <label className="field">
          <span className="field__label">Status</span>
          <select
            className="select"
            value={status}
            onChange={(event) => {
              setStatus(event.target.value as '' | OrderStatus);
              setPage(1);
            }}
          >
            <option value="">Any status</option>
            {STATUSES.map((value) => (
              <option key={value} value={value}>
                {value}
              </option>
            ))}
          </select>
        </label>
        <button type="button" className="btn btn--sm btn--ghost" onClick={orders.reload}>
          Refresh
        </button>
      </div>

      {orders.error && <ErrorNotice error={orders.error} onRetry={orders.reload} />}
      {orders.loading && !orders.data && <Loading />}

      {orders.data && orders.data.items.length === 0 && (
        <EmptyState
          title="No orders yet"
          body="Once you send an order sheet it will appear here, along with its settlement status."
          action={
            <Link to="/" className="btn btn--primary">
              Browse the catalogue
            </Link>
          }
        />
      )}

      {orders.data && orders.data.items.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th>Order</th>
                  <th>Placed</th>
                  <th className="num">Lines</th>
                  <th className="num">Total</th>
                  <th>Status</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {orders.data.items.map((order) => (
                  <tr key={order.id}>
                    <td className="mono">{shortId(order.id)}</td>
                    <td>{dateTime(order.createdAtUtc)}</td>
                    <td className="num">{order.items.length}</td>
                    <td className="num">{money(order.totalAmount)}</td>
                    <td>
                      <StatusPill status={order.status} />
                    </td>
                    <td className="num">
                      <Link to={`/orders/${order.id}`} className="btn btn--sm btn--ghost">
                        Open
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <Pagination
            page={orders.data.page}
            totalPages={orders.data.totalPages}
            totalCount={orders.data.totalCount}
            noun="orders"
            onChange={setPage}
          />
        </>
      )}
    </>
  );
}
