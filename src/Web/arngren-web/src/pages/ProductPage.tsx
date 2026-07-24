import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { catalogApi } from '../api/catalog';
import { useAsync } from '../hooks/useAsync';
import { useSheet } from '../cart/CartContext';
import { dateTime, money } from '../lib/format';
import { ErrorNotice } from '../components/ErrorNotice';
import { Loading } from '../components/Loading';
import { QuantityStepper } from '../components/QuantityStepper';
import { StockGauge } from '../components/StockGauge';

export function ProductPage() {
  const { id = '' } = useParams<{ id: string }>();
  const [quantity, setQuantity] = useState(1);
  const [added, setAdded] = useState(false);
  const { add } = useSheet();
  const navigate = useNavigate();

  const product = useAsync((signal) => catalogApi.getProduct(id, signal), [id]);

  if (product.loading && !product.data) return <Loading rows={2} height="10rem" />;
  if (product.error) return <ErrorNotice error={product.error} onRetry={product.reload} />;
  if (!product.data) return null;

  const item = product.data;

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">
          <Link to="/">Catalogue</Link> / {item.categoryName}
        </span>
        <h1>{item.name}</h1>
        <p className="pagehead__sub">{item.description}</p>
      </div>

      <div className="split">
        <div className="panel">
          <div className="panel__body">
            <dl className="spec">
              <dt>SKU</dt>
              <dd className="mono">{item.sku}</dd>
              <dt>Category</dt>
              <dd>{item.categoryName}</dd>
              <dt>Status</dt>
              <dd>{item.isActive ? 'Available to order' : 'Discontinued'}</dd>
              <dt>Added</dt>
              <dd>{dateTime(item.createdAtUtc)}</dd>
              <dt>Last change</dt>
              <dd>{dateTime(item.updatedAtUtc)}</dd>
              <dt>Product ID</dt>
              <dd className="mono">{item.id}</dd>
            </dl>
          </div>
        </div>

        <div className="panel">
          <div className="panel__body stack">
            <div className="price price--lg">
              <span className="price__unit">kr</span>
              {money(item.price)}
            </div>

            <StockGauge sku={item.sku} />

            {item.isActive ? (
              <>
                <div className="row">
                  <QuantityStepper value={quantity} onChange={setQuantity} />
                  <button
                    type="button"
                    className="btn btn--primary grow"
                    onClick={() => {
                      add(item, quantity);
                      setAdded(true);
                    }}
                  >
                    Add to order sheet
                  </button>
                </div>

                {added && (
                  <div className="notice notice--ok" style={{ marginBottom: 0 }}>
                    <div className="notice__title">Added to your order sheet</div>
                    <div className="notice__body">
                      <button
                        type="button"
                        className="btn btn--sm"
                        onClick={() => navigate('/sheet')}
                      >
                        Review sheet
                      </button>
                    </div>
                  </div>
                )}
              </>
            ) : (
              <div className="notice" style={{ marginBottom: 0 }}>
                <div className="notice__title">Discontinued</div>
                <div className="notice__body">
                  This product is no longer sold and cannot be added to an order.
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </>
  );
}
