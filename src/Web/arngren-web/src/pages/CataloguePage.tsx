import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { catalogApi } from '../api/catalog';
import { useAsync } from '../hooks/useAsync';
import { money } from '../lib/format';
import { ErrorNotice } from '../components/ErrorNotice';
import { EmptyState } from '../components/EmptyState';
import { Loading } from '../components/Loading';
import { Pagination } from '../components/Pagination';
import { StockGauge } from '../components/StockGauge';

const PAGE_SIZE = 12;

export function CataloguePage() {
  const [search, setSearch] = useState('');
  const [applied, setApplied] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [page, setPage] = useState(1);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setApplied(search.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [search]);

  const categories = useAsync((signal) => catalogApi.listCategories(signal), []);

  const products = useAsync(
    (signal) =>
      catalogApi.listProducts(
        {
          search: applied || undefined,
          categoryId: categoryId || undefined,
          page,
          pageSize: PAGE_SIZE,
        },
        signal,
      ),
    [applied, categoryId, page],
  );

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">Trade catalogue</span>
        <h1>Everything, in order</h1>
        <p className="pagehead__sub">
          Mini vehicles, radio control, power and outdoor equipment. Prices in Norwegian kroner,
          availability read live from the stock ledger.
        </p>
      </div>

      <div className="toolbar">
        <label className="field toolbar__search">
          <span className="field__label">Search</span>
          <input
            className="input"
            type="search"
            value={search}
            placeholder="Name, SKU or description"
            onChange={(event) => setSearch(event.target.value)}
          />
        </label>

        <label className="field">
          <span className="field__label">Category</span>
          <select
            className="select"
            value={categoryId}
            onChange={(event) => {
              setCategoryId(event.target.value);
              setPage(1);
            }}
          >
            <option value="">All categories</option>
            {(categories.data ?? []).map((category) => (
              <option key={category.id} value={category.id}>
                {category.name} ({category.productCount})
              </option>
            ))}
          </select>
        </label>

        {(applied || categoryId) && (
          <button
            type="button"
            className="btn btn--sm btn--ghost"
            style={{ marginBottom: '0.1rem' }}
            onClick={() => {
              setSearch('');
              setCategoryId('');
              setPage(1);
            }}
          >
            Clear filters
          </button>
        )}
      </div>

      {products.error && <ErrorNotice error={products.error} onRetry={products.reload} />}

      {products.loading && !products.data && <Loading rows={3} height="9rem" />}

      {products.data && products.data.items.length === 0 && (
        <EmptyState
          title="Nothing matches"
          body="No products match those filters. Clear them to see the full catalogue."
          action={
            <button
              type="button"
              className="btn"
              onClick={() => {
                setSearch('');
                setCategoryId('');
              }}
            >
              Clear filters
            </button>
          }
        />
      )}

      {products.data && products.data.items.length > 0 && (
        <>
          <div className="catalogue">
            {products.data.items.map((product) => (
              <Link key={product.id} to={`/catalogue/${product.id}`} className="card">
                <span className="card__sku">
                  <span>{product.sku}</span>
                  <span>{product.categoryName}</span>
                </span>
                <span className="card__name">{product.name}</span>
                <p className="card__desc">{product.description}</p>
                <span className="card__foot">
                  <span className="price">
                    <span className="price__unit">kr</span>
                    {money(product.price)}
                  </span>
                  <StockGauge sku={product.sku} />
                </span>
              </Link>
            ))}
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
    </>
  );
}
