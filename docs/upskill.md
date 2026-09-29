# Inventory Warehouse .NET Upskill Notes

## Core patterns

- Model stock changes as append-only ledger movements.
- Calculate on-hand quantity by summing movements, then cache balances when needed.
- Transfers are paired movements and must be atomic.
- Adjustments need reason codes, approvers, and audit logs.

## Production checklist

- Wrap transfer writes in a database transaction.
- Check source availability with a row lock or serializable transaction.
- Add location-specific reorder points.
- Add cycle counts and reconciliation flows.

## Interview prompts

- Why is a ledger safer than a mutable quantity field?
- How do you prevent transfer pairs from splitting?
- How would you rebuild stock balances from history?
