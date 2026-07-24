import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../api/client';
import { catalogApi } from '../api/catalog';
import { useAsync } from '../hooks/useAsync';
import { money } from '../lib/format';
import { ErrorNotice } from '../components/ErrorNotice';
import { Loading } from '../components/Loading';
import { Pagination } from '../components/Pagination';

export function ProductsAdminPage() {
  const [page, setPage] = useState(1);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const [sku, setSku] = useState('');
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [price, setPrice] = useState('');
  const [initialStock, setInitialStock] = useState('10');

  const [repricing, setRepricing] = useState<string | null>(null);
  const [newPrice, setNewPrice] = useState('');

  const categories = useAsync((signal) => catalogApi.listCategories(signal), []);
  const products = useAsync(
    (signal) => catalogApi.listProducts({ includeInactive: true, page, pageSize: 20 }, signal),
    [page],
  );

  const run = async (action: () => Promise<unknown>, message: string) => {
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      await action();
      setNotice(message);
      products.reload();
      categories.reload();
    } catch (caught) {
      setError(
        caught instanceof ApiError ? caught : new ApiError(0, 'The change failed', String(caught)),
      );
    } finally {
      setBusy(false);
    }
  };

  const createProduct = (event: FormEvent) => {
    event.preventDefault();
    void run(async () => {
      await catalogApi.createProduct({
        sku,
        name,
        description,
        categoryId,
        price: Number(price),
        initialStock: Number(initialStock),
      });
      setSku('');
      setName('');
      setDescription('');
      setPrice('');
    }, `${sku.toUpperCase()} added. Inventory opens a stock record from the ProductCreated event.`);
  };

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">Back office</span>
        <h1>Product management</h1>
        <p className="pagehead__sub">
          Adding a product publishes an event; the warehouse opens the matching stock record on its
          own. Repricing publishes a separate event so downstream services can react.
        </p>
      </div>

      {error && <ErrorNotice error={error} />}
      {notice && (
        <div className="notice notice--ok">
          <div className="notice__title">{notice}</div>
        </div>
      )}

      <div className="split">
        <div>
          {products.loading && !products.data && <Loading />}

          {products.data && (
            <>
              <div className="table-wrap">
                <table className="data">
                  <thead>
                    <tr>
                      <th>SKU</th>
                      <th>Product</th>
                      <th>Category</th>
                      <th className="num">Price</th>
                      <th>State</th>
                      <th />
                    </tr>
                  </thead>
                  <tbody>
                    {products.data.items.map((product) => (
                      <tr key={product.id}>
                        <td className="mono">{product.sku}</td>
                        <td>
                          <Link to={`/catalogue/${product.id}`}>{product.name}</Link>
                        </td>
                        <td className="muted">{product.categoryName}</td>
                        <td className="num">
                          {repricing === product.id ? (
                            <input
                              className="input input--mono"
                              style={{ width: '7rem' }}
                              type="number"
                              step="0.01"
                              value={newPrice}
                              autoFocus
                              onChange={(event) => setNewPrice(event.target.value)}
                            />
                          ) : (
                            money(product.price)
                          )}
                        </td>
                        <td>
                          {product.isActive ? (
                            <span className="pill pill--ok">Active</span>
                          ) : (
                            <span className="pill pill--neutral">Discontinued</span>
                          )}
                        </td>
                        <td className="num">
                          <span className="row" style={{ justifyContent: 'flex-end', gap: '0.4rem' }}>
                            {repricing === product.id ? (
                              <>
                                <button
                                  type="button"
                                  className="btn btn--sm"
                                  disabled={busy}
                                  onClick={() =>
                                    void run(async () => {
                                      await catalogApi.changePrice(product.id, Number(newPrice));
                                      setRepricing(null);
                                    }, `${product.sku} repriced.`)
                                  }
                                >
                                  Save
                                </button>
                                <button
                                  type="button"
                                  className="btn btn--sm btn--ghost"
                                  onClick={() => setRepricing(null)}
                                >
                                  Cancel
                                </button>
                              </>
                            ) : (
                              <>
                                <button
                                  type="button"
                                  className="btn btn--sm btn--ghost"
                                  onClick={() => {
                                    setRepricing(product.id);
                                    setNewPrice(String(product.price));
                                  }}
                                >
                                  Reprice
                                </button>
                                {product.isActive && (
                                  <button
                                    type="button"
                                    className="btn btn--sm btn--danger"
                                    disabled={busy}
                                    onClick={() =>
                                      void run(
                                        () => catalogApi.discontinue(product.id),
                                        `${product.sku} discontinued.`,
                                      )
                                    }
                                  >
                                    Discontinue
                                  </button>
                                )}
                              </>
                            )}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <Pagination
                page={products.data.page}
                totalPages={products.data.totalPages}
                totalCount={products.data.totalCount}
                noun="products"
                onChange={setPage}
              />
            </>
          )}
        </div>

        <form className="panel" onSubmit={createProduct}>
          <div className="panel__head">
            <span className="eyebrow">Add a product</span>
          </div>
          <div className="panel__body">
            <label className="field">
              <span className="field__label">SKU</span>
              <input
                className="input input--mono"
                value={sku}
                required
                maxLength={32}
                placeholder="ARN-HOV-500"
                onChange={(event) => setSku(event.target.value.toUpperCase())}
              />
            </label>

            <label className="field">
              <span className="field__label">Name</span>
              <input
                className="input"
                value={name}
                required
                maxLength={200}
                onChange={(event) => setName(event.target.value)}
              />
            </label>

            <label className="field">
              <span className="field__label">Description</span>
              <textarea
                className="textarea"
                value={description}
                maxLength={2000}
                onChange={(event) => setDescription(event.target.value)}
              />
            </label>

            <label className="field">
              <span className="field__label">Category</span>
              <select
                className="select"
                value={categoryId}
                required
                onChange={(event) => setCategoryId(event.target.value)}
              >
                <option value="">Choose a category</option>
                {(categories.data ?? []).map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
            </label>

            <div className="grid-2">
              <label className="field">
                <span className="field__label">Price</span>
                <input
                  className="input input--mono"
                  type="number"
                  step="0.01"
                  min="0.01"
                  value={price}
                  required
                  onChange={(event) => setPrice(event.target.value)}
                />
              </label>

              <label className="field">
                <span className="field__label">Opening stock</span>
                <input
                  className="input input--mono"
                  type="number"
                  min="0"
                  value={initialStock}
                  required
                  onChange={(event) => setInitialStock(event.target.value)}
                />
              </label>
            </div>

            <button type="submit" className="btn btn--primary" style={{ width: '100%' }} disabled={busy}>
              {busy ? 'Adding…' : 'Add product'}
            </button>
          </div>
        </form>
      </div>
    </>
  );
}
