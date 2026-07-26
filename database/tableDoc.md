Good instinct to ask — understanding *why* each field exists is what separates "I copied a schema" from "I understand the business." Let's go table by table.

## Staff

| Field | Why it's there |
|---|---|
| Username / PasswordHash | Login credentials — only Staff need these, since Partners never log in |
| FullName | Display name for UI and audit trails (who assigned/completed what) |
| Role | Drives what the app lets them do — Admin/Manager/Worker gate different screens and permissions |
| Status | Lets you deactivate someone (e.g. they left the company) without deleting their row — you need to keep them because old Orders/StockTransactions still reference their StaffId |
| CreatedDate | Basic audit trail — when the account was made |

## Partner

| Field | Why it's there |
|---|---|
| Name, Phone, Email, Address | Contact info — you need to know who to call/ship to/order from |
| Type | Distinguishes Customer from Supplier *without* needing two separate tables — a query like `WHERE Type = 'Supplier'` filters the same table both ways |

## Product

| Field | Why it's there |
|---|---|
| SKU | The real-world unique identifier warehouses use — humans (workers) refer to items by SKU, not by database ID |
| Unit | "pcs", "roll", "pair" — matters because you can't add 5 pcs + 3 rolls meaningfully; keeps quantities interpretable |
| Category | Grouping for filtering/reporting (e.g. "show all Electrical products") |
| **ReorderLevel** | The minimum quantity you want on hand before you need to reorder. It's a **business rule stored as data** — instead of hardcoding "if stock < 200 alert" in code, you store the threshold per-product (bolts might need 200, gloves might only need 50). Your reporting screen would compare `CurrentStock` (computed from StockTransaction) against this to flag "needs reordering." Without it, there's no way to distinguish "5 units left, that's fine" from "5 units left, that's a crisis" |

## Location

| Field | Why it's there |
|---|---|
| Code | Physical, human-readable label a worker actually sees on a shelf (e.g. "A1-02") — this is what goes on a pick list |
| Zone | Groups locations for reporting/navigation (e.g. "Zone A is receiving, Zone C is shipping") |
| Description | Free-text clarification for humans, not used in logic |

## Orders

| Field | Why it's there |
|---|---|
| Type | Purchase vs Sales — same table, same shape, opposite direction of stock flow. Avoids duplicating the header structure into two tables for what's structurally identical |
| PartnerId | Who this order is with — a Supplier if Purchase, a Customer if Sales |
| CreatedByStaffId | Accountability — who entered this order, in case something needs correcting |
| OrderDate | When it was created — needed for reporting, sorting, and "how long has this been pending" checks |
| Status | Drives the whole approval workflow (Pending → Approved → Completed) — this is the field your business logic checks constantly |

## OrderDetail

| Field | Why it's there |
|---|---|
| OrderId, ProductId | The two things being linked — this table exists *because* one order can have many products (many-to-many between Orders and Products, resolved into a join table with extra data) |
| Quantity | How many of that product were requested — this is your "expected" number, compared later against what was actually received/picked |
| UnitPrice | Price *at the time of the order* — not pulled from Product, because prices change over time and an old order shouldn't retroactively change value when you update a product's current price. This is a good example of "why does this look duplicated" having a real reason |

## StockTransaction

| Field | Why it's there |
|---|---|
| ProductId, LocationId | What moved, and where — the two things you need to compute "how much of X is at location Y" |
| OrderId (nullable) | Links back to the order that caused this movement, *when there is one* — nullable because adjustments and internal transfers aren't tied to any order |
| StaffId | Who performed the physical action — accountability, and useful if a count is later found wrong |
| Type | In/Out/Transfer/Adjustment — tells you *why* the stock moved, which matters for reporting (e.g. "how much came from actual sales vs. shrinkage adjustments") |
| Quantity | Signed (+/-) so a plain `SUM()` gives correct current stock without needing `CASE WHEN Type = 'In' THEN +Quantity ELSE -Quantity` logic everywhere |
| TransactionDate | When it happened — this is what makes it a ledger instead of a snapshot; you can reconstruct stock level at any past point in time by summing everything up to that date |

## WorkAssignment

| Field | Why it's there |
|---|---|
| OrderId (nullable) | Which order this task serves — nullable because StockCheck tasks aren't tied to any order |
| StaffId | Who's doing the work — the "who" in your who/what/when/where |
| LocationId | Where they need to go — the "where" |
| TaskType | What kind of work — the "what" |
| AssignedDate / DueDate | When it was handed out, and when it's expected done — lets a manager see overdue tasks |
| StartedDate / CompletedDate | Actual timestamps of when work began/ended — different from DueDate (the plan) vs these (the reality), useful for measuring how long tasks actually take |
| Status | Drives the Pending → InProgress → Done lifecycle we mapped out earlier |

**The pattern worth noticing across all of this:** every field either (a) identifies *what* something is, (b) identifies *who* is responsible, (c) identifies *when* something happened, or (d) encodes a business rule as data instead of hardcoded logic (like ReorderLevel, or UnitPrice being snapshotted). If you can categorize a field into one of those four buckets when your teacher asks "why does this exist," you're in good shape.