# Inventory Warehouse .NET Upskill Notes

The whole API is [server/Program.cs](../server/Program.cs): 49 lines of ASP.NET Core minimal APIs (`net8.0`) over an in-memory ledger. This guide traces it, compares it with the TypeScript twin (`newcodex3-33-inventory-warehouse-manager`), and gives exercises. Nothing here was built or run; framework defaults are marked **(verify)**.

## 1. Program.cs Trace

| Lines | What it does | Notes |
| --- | --- | --- |
| 1-4 | Builder, allow-any CORS policy, `UseCors()` | No auth, no health route |
| 6-10 | Two products in a fixed array | No product create route |
| 11-16 | Ledger: `List<StockMovement>` with Keyboard +50 and -12, Monitor +6 | Same seed as the TypeScript twin |
| 18-23 | `GET /api/stock` sums each product's movements across all locations and projects to `StockView` with `LowStock = onHand <= ReorderPoint` | Keyboard 38 (not low), Monitor 6 (low) |
| 25-30 | `POST /api/movements` appends whatever was posted | `Type` is the `MovementType` enum, but the quantity sign is unchecked |
| 32-40 | `POST /api/transfers` sums the source **location's** stock, returns 409 `Conflict` if `onHand < Quantity`, else adds a `TransferOut`/`TransferIn` pair with a `Guid` reference | The check that the TypeScript twin lacks |
| 44-49 | Positional records and the enum | Records are immutable, which suits ledger rows |

## 2. What the Transfer Gets Right, and What It Misses

Right: the check is at the right grain, `(productId, locationId)`, so the "transfer out of an empty location" bug that the TypeScript twin has is blocked. The reference is a GUID, so pairs cannot collide.

Missed:

- **Negative or zero quantities.** `Quantity` is a plain `int`. With `-5`, the check `onHand < -5` is false for any non-negative balance, so the transfer goes through and moves stock **backwards** (`TransferOut` of `+5` at the source). Add `if (input.Quantity <= 0) return Results.BadRequest(...)`.
- **`FromLocationId == ToLocationId`** is allowed.
- **Check-then-act race.** Lines 34-38 read a sum and then add two rows. Kestrel serves requests on thread-pool threads, so two concurrent transfers can both read "6 available" and together move 12. Concurrent `List<T>.Add` calls can also corrupt the list itself; `List<T>` is not thread-safe. A `lock` around the read-check-write block fixes both in memory. A database version needs a transaction with a row lock or serializable isolation.
- **Raw movements** (lines 25-30) bypass every rule: `Receive` with `-100` is accepted.

## 3. Behaviour to Expect (read, not run)

| Request | Expected |
| --- | --- |
| `"type": "Receive"` as a string | Fails to bind (400) unless a `JsonStringEnumConverter` is registered; enums are numbers by default **(verify)** |
| `"type": 0` | Binds as `Receive` |
| `"type": 99` | Binds to an undefined enum value; System.Text.Json does not range-check numeric enums **(verify)** |
| Insufficient stock | 409 with a JSON string body |
| `GET /health` | 404 (no route) |

## 4. Cross-Stack Comparison

| Concern | .NET (this repo) | TypeScript twin |
| --- | --- | --- |
| Availability check | Per location, 409 | None (verified: 1000 units moved out of an empty location) |
| Transfer quantity | any `int` | positive integer (zod) |
| Movement type | enum | any string |
| Reference | `Guid` | `Date.now()`, which can collide |
| Thread safety | `List<T>` shared across threads | single-threaded event loop |
| Invalid input | 400 binding error **(verify)** | 500 HTML (verified) |

## 5. Exercises

**N1. Positive quantities.** Goal: reject `Quantity <= 0` on transfers. Check: a `-5` transfer returns 400 and the ledger is unchanged.

**N2. Lock the transfer.** Goal: wrap lines 34-38 in `lock (movements) { ... }`, and the reads in `/api/stock` too. Check: write out the interleaving that double-spends without the lock (A reads 6, B reads 6, A adds, B adds) and explain which line now blocks B.

**N3. Sign rules.** Goal: in `/api/movements`, require `Receive`/`TransferIn` > 0, `Ship`/`TransferOut` < 0, and `Adjust` non-zero. Check: `Receive -100` returns 400.

**N4. Defined enums only.** Goal: reject `!Enum.IsDefined(input.Type)`. Check: `"type": 99` returns 400.

**N5. Per-location view.** Goal: add `GET /api/stock/{productId}/locations` using `GroupBy(m => m.LocationId)`. Check: after a transfer of 3 Monitors from `loc-b` to `loc-c`, the endpoint shows `loc-b: 3` and `loc-c: 3`.

**N6. EF Core transaction (design).** Goal: sketch the persisted transfer with `BeginTransactionAsync(IsolationLevel.Serializable)`. Check: explain what the second concurrent transaction experiences (it blocks or fails with a serialization error that you retry).

## 6. Production Checklist

- Transactional transfers with a row lock or serializable isolation (N2, N6).
- Positive quantities and sign rules (N1, N3).
- Location-specific reorder points and a per-location stock view (N5).
- Adjustments with reason codes, approvers, and an author on every movement.
- Cycle counts and reconciliation against the ledger.

## 7. Interview Prompts

- Why is a ledger safer than a mutable quantity field?
- How do you prevent transfer pairs from splitting, and from double-spending?
- How would you rebuild stock balances from history?
- Why does the TypeScript twin's product-level total fail to reveal a bad transfer?

## Verification Notes

Refined on 2026-10-06 by reading `Program.cs` alongside the TypeScript twin, whose behaviour was verified by running it. No `dotnet` commands were run. The client is a hardcoded mock that does not call the API, and its `tsconfig.json` extends a base file that only exists in the parent monorepo.
