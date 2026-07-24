import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ApiError } from '../api/client';
import { orderingApi } from '../api/ordering';
import { useAuth } from '../auth/AuthContext';
import { useSheet } from '../cart/CartContext';
import { money } from '../lib/format';
import { EmptyState } from '../components/EmptyState';
import { ErrorNotice } from '../components/ErrorNotice';
import { QuantityStepper } from '../components/QuantityStepper';

export function SheetPage() {
  const { lines, total, setQuantity, remove, clear } = useSheet();
  const { user } = useAuth();
  const navigate = useNavigate();

  const [address, setAddress] = useState('Storgata 1, 0155 Oslo');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);

  if (lines.length === 0) {
    return (
      <>
        <div className="pagehead">
          <span className="eyebrow">Order sheet</span>
          <h1>Your sheet is empty</h1>
        </div>
        <EmptyState
          title="Nothing on the sheet yet"
          body="Add products from the catalogue and they will collect here until you send the order."
          action={
            <Link to="/" className="btn btn--primary">
              Browse the catalogue
            </Link>
          }
        />
      </>
    );
  }

  const submit = async () => {
    setSubmitting(true);
    setError(null);
    try {
      const order = await orderingApi.place({
        shippingAddress: address,
        lines: lines.map((line) => ({ productId: line.productId, quantity: line.quantity })),
      });
      clear();
      navigate(`/orders/${order.id}`);
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught
          : new ApiError(0, 'Could not send the order', String(caught)),
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">Order sheet</span>
        <h1>Review and send</h1>
        <p className="pagehead__sub">
          Prices are confirmed against the catalogue when the order is sent, and stock is held by
          the warehouse a moment later.
        </p>
      </div>

      {error && <ErrorNotice error={error} />}

      <div className="split">
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th>SKU</th>
                <th>Product</th>
                <th className="num">Unit</th>
                <th>Quantity</th>
                <th className="num">Line total</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {lines.map((line) => (
                <tr key={line.productId}>
                  <td className="mono">{line.sku}</td>
                  <td>
                    <Link to={`/catalogue/${line.productId}`}>{line.name}</Link>
                  </td>
                  <td className="num">{money(line.unitPrice)}</td>
                  <td>
                    <QuantityStepper
                      value={line.quantity}
                      onChange={(value) => setQuantity(line.productId, value)}
                    />
                  </td>
                  <td className="num">{money(line.unitPrice * line.quantity)}</td>
                  <td className="num">
                    <button
                      type="button"
                      className="btn btn--sm btn--ghost"
                      onClick={() => remove(line.productId)}
                    >
                      Remove
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="panel">
          <div className="panel__head">
            <span className="eyebrow">Send order</span>
          </div>
          <div className="panel__body">
            <label className="field">
              <span className="field__label">Delivery address</span>
              <textarea
                className="textarea"
                value={address}
                onChange={(event) => setAddress(event.target.value)}
              />
            </label>

            <div className="sheet-total">
              <span className="eyebrow">Total</span>
              <span className="price">
                <span className="price__unit">kr</span>
                {money(total)}
              </span>
            </div>

            {user ? (
              <button
                type="button"
                className="btn btn--primary"
                style={{ width: '100%', marginTop: '1rem' }}
                disabled={submitting || address.trim().length === 0}
                onClick={submit}
              >
                {submitting ? 'Sending…' : 'Send order'}
              </button>
            ) : (
              <div className="notice" style={{ marginTop: '1rem', marginBottom: 0 }}>
                <div className="notice__title">Sign in to send this order</div>
                <div className="notice__body">
                  Your sheet is kept while you sign in.
                  <br />
                  <Link to="/sign-in" className="btn btn--sm" style={{ marginTop: '0.5rem' }}>
                    Sign in
                  </Link>
                </div>
              </div>
            )}

            <p className="field__hint" style={{ marginTop: '0.75rem' }}>
              The order is accepted immediately and confirmed once the warehouse holds the stock.
            </p>
          </div>
        </div>
      </div>
    </>
  );
}
