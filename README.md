# 33. Inventory & Warehouse Manager (.NET + React)

An ASP.NET Core (`net8.0`) and React TypeScript learning app for ledger-style inventory: products, warehouse locations, stock movements, transfers, and low-stock alerts. It is the .NET twin of `newcodex3-33-inventory-warehouse-manager`.

## What is inside

| Path | What it is |
| --- | --- |
| `server/Program.cs` | The whole minimal API in 49 lines: a stock summary derived from the ledger, raw movement append, and transfers that check the source location's balance |
| `server/InventoryWarehouse.Api.csproj` | Web SDK, `net8.0`, no package references |
| `client/` | A hardcoded dashboard mock; it does not call the API |
| `docs/upskill.md` | Trace, cross-stack comparison, exercises |

Not implemented: purchase orders, adjustments with reasons, location entities, authentication, and thread-safe storage. Transfers accept zero or negative quantities.

Inferred and not run: `dotnet run --project server` with a .NET 8 SDK.

Start with [docs/upskill.md](docs/upskill.md).
