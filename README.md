# MiniStock

A small inventory and order management application built with .NET Framework 4.8, ASP.NET MVC 5.2.9, and Entity Framework 6.5.1. The user interface uses Razor, jQuery 3.7, and Bootstrap. This project extends the existing application rather than replacing it with a newly scaffolded solution.

The main focus is reliable stock management, transactional order processing, historical prices, and reproducible verification of database behavior under concurrent requests.

## Application screenshots

The original ASP.NET MVC 5 Razor product and order list views were rendered in a local .NET 10 compatibility preview using the same CSS files and synthetic sample records. These screenshots represent the actual source design, not a redesigned interface. The Windows MVC 5 runtime and SQL Server operations were not tested through this preview. The repository retains the original .NET Framework 4.8 sources.

**Product list**

[![MiniStock product list](docs/screenshots/products.jpg)](docs/screenshots/products.jpg)

**Order list**

[![MiniStock order list](docs/screenshots/orders.jpg)](docs/screenshots/orders.jpg)

## Getting started

### Prerequisites and configuration

1. On Windows, install Visual Studio with the **ASP.NET and web development** workload, the .NET Framework 4.8 targeting pack, and SQL Server Express LocalDB. The development and testing environment was Visual Studio 2026 Community. The classic `MiniStock.sln` file is also included for Visual Studio 2022; both `.sln` and `.slnx` open the same existing project.
2. Clone the repository and open `MiniStock.sln` (the recommended entry point for Visual Studio 2022). Restore NuGet packages in Solution Explorer, or use `nuget restore MiniStock/packages.config -PackagesDirectory packages`.
3. Copy `MiniStock/ConnectionStrings.example.config` to `ConnectionStrings.config` in the same directory. The example uses LocalDB with Windows authentication:

   ```xml
   <connectionStrings>
     <add name="StockDb"
          connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=MiniStock;Integrated Security=True;MultipleActiveResultSets=True"
          providerName="System.Data.SqlClient" />
   </connectionStrings>
   ```

   For SQL Server Express, change the server to `.\SQLEXPRESS`. A developer using an existing remote database can keep their own connection string in this file. **Git ignores this file.** Web.config loads it through `<connectionStrings configSource="ConnectionStrings.config" />`. Place the actual configuration file securely and separately when publishing to a hosting provider; the example file does not automatically become the real configuration file.
4. Select MiniStock as the default project in Visual Studio Package Manager Console and run:

   ```powershell
   Update-Database -ProjectName MiniStock -StartupProjectName MiniStock
   ```

   A migration already exists; do not run `Enable-Migrations` again or generate a new `InitialCreate` migration. This creates four tables, foreign keys, a unique SKU index, and CHECK constraints. An empty product table is seeded with Kalem (Pen) 100, Defter (Notebook) 50, Silgi (Eraser) 3, Cetvel (Ruler) 1, and Çanta (Bag) 0. Seeding does not reset the stock quantities of existing products.
5. Set MiniStock as the startup project and launch it with F5 or Ctrl+F5. The initial page is the product list. Visual Studio opens its own IIS Express address.

## Features and business rules

- `/Products`: search by name, SQL-side `Count`, stable ordering with `OrderBy(Name).ThenBy(Id)`, and pagination with `Skip/Take` for 10 records per page.
- `/Products/Create` and `/Products/Edit/{id}`: name and SKU are required; SKU must be unique, price must be positive and within decimal(18,2), and stock must not be negative. Turkish price input uses a comma, such as `12,50`; input with a decimal point or more than two decimal places is rejected. Field errors are shown beside the relevant inputs. For simplicity, the product form uses server-side validation.
- SKU availability is queried first, but the database's unique index is what prevents race-condition duplicates. SQL errors 2601/2627 are translated into a meaningful validation message next to the SKU field.
- Product editing uses `UPDATE ... WHERE Id=... AND Stock=OriginalStock`. If an order changes stock while the form is open, the edit cannot overwrite the newer quantity with an old value. Refresh the form before trying again. This is not a general-purpose versioning mechanism for every field.
- `/Orders/Create`: jQuery supports adding/removing up to 100 rows with an AJAX form POST. The same product appearing in two rows is rejected. Customer name, product, and quantity are validated on the server. A successful request shows the order number; insufficient stock identifies the affected product.
- `/Orders`: all orders, line counts, and total amounts are loaded through a single SQL projection. Lazy loading is disabled, so listing orders does not issue N+1 queries.
- `/Products/History/{id}`: displays order-related stock movements with the actual application label `Sipariş #id` (Order #id) and a UTC date. Manual stock corrections through the product screen do not create order movements.
- Client-supplied prices and totals are not accepted. `UnitPrice` is a snapshot of the database price at order time. Subsequent price changes do not alter historical orders.
- All data-mutating controller actions have `[HttpPost, ValidateAntiForgeryToken]`. AJAX sends the hidden token via `serialize()`. SQL and framework error details are not exposed to the user.

## Transactions and concurrent sales of the last item

`Services/OrderService.cs` opens `BeginTransaction(ReadCommitted)` on a single context. Each product is read in ascending Id order using a parameterized `SELECT ... WITH (UPDLOCK, HOLDLOCK)` query. Locks are held until the end of the transaction. If two requests attempt to buy the last Cetvel (Ruler), the second waits for the first and then sees stock 0 and is rejected. Consistent lock ordering reduces deadlock risk. A deadlock or connection error returns a generic error rather than automatically resubmitting the order.

The first `SaveChanges` persists the order, its lines, and stock changes. Once the order number is available, the second `SaveChanges` writes stock movements with the actual application label `Sipariş #numara` (Order #number). **Both operations execute within the same open SQL transaction.** Only after both succeed does `Commit` execute. If an error exits the `using` block without committing, the transaction is disposed and rolled back. Even if movement insertion fails after the first save, neither stock changes nor order data remain committed. This failure was deliberately induced in testing with an EF command interceptor.

Microsoft references: [EF6 transactions](https://learn.microsoft.com/en-us/ef/ef6/saving/transactions), [SQL locking hints](https://learn.microsoft.com/en-us/sql/t-sql/queries/hints-transact-sql-table), and [AntiForgeryToken](https://learn.microsoft.com/en-us/aspnet/mvc/overview/security/xsrfcsrf-prevention-in-aspnet-mvc-and-web-pages).

## Manual acceptance scenarios

Do not delete existing records or modify seeding to reset stock. Choose a separate LocalDB database name and run `Update-Database`. Use independent test databases to run scenarios A and B from their respective initial stock quantities. The Turkish product names below are the original labels stored by the application.

| Scenario | Action | Expected result |
|---|---|---|
| A | Enter a customer and submit Kalem × 2 and Defter × 5 | Order number; stock 98/45; 2 lines, 2 movements; total 220 TL |
| B | With initial stock quantities, submit Kalem × 2 and Silgi × 5 | Error for Silgi; Kalem 100, Silgi 3; Orders/OrderLines/StockMovements counts unchanged |
| C | Send the tokenless request below from DevTools Console on the order page | HTTP error response; stock and record counts remain unchanged |

```javascript
$.ajax({
  url: '/Orders/Create', type: 'POST',
  data: { CustomerName: 'Token kontrolü', 'Lines[0].ProductId': 1, 'Lines[0].Quantity': 1 }
}).fail(function (xhr) { console.log(xhr.status); });
```

The token error is rejected in the MVC filter layer before the action runs (HTTP 500 and a generic error page in this application). For a successful order, use the normal button on the page. To test the last Cetvel, simultaneously submit an order for one unit from two separate browsers/sessions; exactly one should succeed.

Verify before and after using SSMS:

```sql
SELECT Name, Sku, Stock FROM dbo.Products ORDER BY Id;
SELECT COUNT(*) AS OrdersCount FROM dbo.Orders;
SELECT COUNT(*) AS LinesCount FROM dbo.OrderLines;
SELECT COUNT(*) AS MovementsCount FROM dbo.StockMovements;
SELECT * FROM dbo.StockMovements ORDER BY Id DESC;
```

## Reproducible automated tests

From the repository root, using PowerShell 7:

```powershell
# Build the application and compile Razor views; not a SQL test
./Tests/Run-Tests.ps1

# New, isolated LocalDB database: migration Up/Down/Up, seeding, and transaction tests
./Tests/Run-Tests.ps1 -LocalDb

# Create and clean up unique TEST- products in the configured SQL database
./Tests/Run-Tests.ps1 -RunSql

# While the application is running: replace the URL with your Visual Studio address
./Tests/Http-Smoke.ps1 -BaseUrl http://localhost:53721
```

`-LocalDb` removes only the `MiniStockAcceptance_<GUID>` database that it creates; it does not delete the `MiniStock` database. SQL tests do not modify existing products and clean up only the unique test products and orders created for that run. Gaps in identity values are normal. Git ignores test output directories and connection file copies. The HTTP test must access the same configured database as the application. Do not perform other user operations while it runs, since scenario C compares record counts before and after.

In the automated transaction test, scenario B follows A and checks that Kalem's current stock of 98 remains unchanged; when manually running an independent B scenario, the starting stock is 100. The original seeded products are not themselves used by automated tests.

## Verification status — October 20, 2026

- Debug build and Razor view compilation succeeded.
- The existing remote SQL Server passed 20 checks covering A/B, the last Cetvel race, historical price snapshots, invalid/duplicate order rows, and Turkish decimal input.
- Migration Up/Down/Up, preservation of existing stock during seeding, and transaction checks succeeded on a separate LocalDB database. A total of 22 checks passed, including failure injection during the second SaveChanges; see TESTING.md for details.
- IIS Express verified scenario C: tokenless POST rejection with no database changes. Pages, field validation, AJAX error responses, and concurrent SKU creation were also verified.
- Dynamic line addition/removal and Turkish characters were checked in the browser.

These results document the original verification environment. The screenshot compatibility preview described above is separate and does not replace those Windows and SQL Server tests.

## Specification differences and scope

The default database connection on the original development machine was retained as a remote MonsterASP SQL Server at the user's request. This is different from the specification's SQL Server Express/LocalDB requirement. **LocalDB setup and real tests on a separate LocalDB database were completed; the provided LocalDB example configuration is suitable for a delivery demonstration.** The connection string is externalized through Web.config's `configSource` mechanism. The actual password is not included in the public repository.

The stored procedure bonus was not implemented. The required order transaction flow and concurrency bonus were completed. User authentication and authorization, order idempotency keys, and production monitoring were not included in scope. If a network response is lost, check the order list before resubmitting an order.

## Git history and secrets

The initial inspection found no `.git` directory or history in the original folder, and the supplied remote repository was empty. The first actual commit recorded the existing sources and externalized the connection configuration. Subsequent commits correspond to real work stages; commit dates were not altered and artificial history was not created. Git ignores `bin`, `obj`, `.vs`, `packages`, personal settings, and the actual connection file. The new repository history was also checked for real connection secrets. Historical leaks in other folders or repositories are outside the scope of that check.
