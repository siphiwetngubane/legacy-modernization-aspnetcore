# arngren-web

React + TypeScript front end for the Arngren platform. Talks to the four services
through the gateway on port 5000 — it never addresses a service directly.

## Running it

Start the backend first (gateway + all four services), then:

```bash
cd src/Web/arngren-web
npm install
npm run dev
```

Open <http://localhost:5173>.

The dev server proxies everything under `/gw` to `http://localhost:5000`, so the
browser makes no cross-origin requests and you don't need to touch CORS. Sign in
with `admin@arngren.no` / `Admin!23` — the sign-in screen lists all three demo
accounts and fills them in for you.

| Command | Does |
|---|---|
| `npm run dev` | Dev server with hot reload on :5173 |
| `npm run build` | Typecheck, then bundle to `dist/` |
| `npm run preview` | Serve the built bundle |
| `npm run typecheck` | Types only, no bundle |

To serve the built site from somewhere other than the Vite dev server, set
`VITE_API_BASE_URL` to the gateway's address (see `.env.example`). The gateway
already allows any origin in development.

## How it's put together

```
src/
  api/          one module per service, mirroring the gateway's route prefixes
    client.ts   bearer token, correlation ID, problem-details → typed ApiError
  auth/         token storage, role checks, route guarding
  cart/         the order sheet, held in the browser until it is sent
  components/   layout, saga tracker, stock gauge, tables, controls
  pages/        one file per screen
  types.ts      TypeScript mirrors of the C# DTOs
```

**The API layer follows the service boundaries.** `catalogApi`, `inventoryApi`,
`orderingApi` and `identityApi` are separate modules because they are separate
services — if one gets extracted, split or versioned, only its module changes.

**Errors keep their correlation ID.** Every request sends `X-Correlation-Id`, and
`ErrorNotice` displays the ID that comes back on a failure, so a message on screen
can be matched to the exact request in the service logs.

**Client-side role checks are a convenience, not a control.** `ProtectedRoute`
only avoids rendering a screen that would immediately 403 — the services enforce
the same rules on every request regardless.

## The order flow

Placing an order is the interesting part, because it isn't a single transaction:

1. Ordering validates pricing against Catalog, saves the order as `AwaitingStock`
   and returns **202 Accepted**.
2. Inventory reserves the stock in response to `OrderPlaced`.
3. Ordering settles the order to `Confirmed` or `Rejected`.

Rather than hide that behind a spinner, the order page polls every 1.5 seconds and
shows the sequence as it happens — including the name of the integration event
that carries each hand-off. Watching an order go from amber to green is the
clearest demonstration of the architecture in the whole system.

Cancelling a confirmed order publishes `OrderCancelled`, and the reserved stock
comes back — visible on the stock screen.

## A trade-off worth naming

The catalogue composes availability in the browser: Catalog owns the product,
Inventory owns the stock, so a product card fetches its own stock gauge. That's an
extra request per card. A production storefront would put a read model or a
backend-for-frontend in front of it and serve both in one response. The naive
version is used here because it keeps the service boundaries honest and visible.

## Screens

| Route | Who | What |
|---|---|---|
| `/` | anyone | Catalogue with search, category filter, live availability |
| `/catalogue/:id` | anyone | Product detail, add to order sheet |
| `/sheet` | anyone | Order sheet; sending requires sign-in |
| `/orders` | signed in | Your orders — all orders for an admin |
| `/orders/:id` | signed in | Order detail with the live settlement tracker |
| `/stock` | staff, admin | Stock positions, adjustments, movement history |
| `/products` | staff, admin | Add products, reprice, discontinue |
| `/accounts` | admin | Roles and account state |
