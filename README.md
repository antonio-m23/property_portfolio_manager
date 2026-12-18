# 🏠 Real Estate Portfolio Dashboard

A Windows desktop application developed in **C# with .NET 10 and Windows Forms**, designed to manage real estate properties, rental contracts, payments, operating expenses, maintenance, and investment performance.

The project aims to provide property owners with a centralized tool for monitoring their real estate portfolio, tracking rental income, managing financial records, and evaluating investment results.

The application is designed around a **modular architecture**, separating the user interface, data models, business logic, and database operations to keep the code organized and maintainable.

**Project Status:** In Development

---

## ✨ Features

The checklist tracks the features planned for the first release.

- [x] **Property Management** — Create, view, edit, and delete properties with acquisition details, optional floor area, and expected monthly rent.
- [ ] **Occupancy Status** — Derive occupancy and sale status from contracts and sales.
- [ ] **Tenant & Contract Management** — Manage tenant records, rental contracts, and contract history.
- [ ] **Rent Payment Tracking** — Automatically generate monthly rent obligations and track paid, pending, and overdue payments.
- [ ] **Maintenance Management** — Organize maintenance requests by priority, status, and scheduled dates.
- [ ] **Expense Tracking** — Record operating expenses and maintenance costs without duplicate entries.
- [ ] **Deadlines & Reminders** — Monitor contract expirations, payment deadlines, maintenance schedules, and custom reminders.
- [ ] **Financial Performance** — Analyze rental income, operating expenses, investment recovery, and property profitability.
- [ ] **Property Sales** — Record property sales while preserving historical financial information.
- [ ] **Portfolio Dashboard** — Display essential portfolio statistics and items requiring attention.


---

## 🏗️ Current Implementation

The application currently includes the following components.

- **Modern Windows Forms Interface** — A resizable desktop layout with a navy sidebar, page header, and dedicated content area.
- **Dynamic Navigation** — Seven navigable screens (Dashboard, Properties, Contracts, Payments, Maintenance, Deadlines, and Performance), with automatic page titles and active navigation highlighting.
- **Modular UI Architecture** — Separate `UserControl` views and reusable navigation logic.
- **SQLite Integration** — Automatic initialization of a local SQLite database using `Microsoft.Data.Sqlite`.
- **Database Schema** — Eight relational tables, five indexes, and six integrity triggers.
- **Data Integrity** — Foreign key constraints, validation rules, duplicate prevention, and database-level protection against overlapping rental contracts and conflicting property sales.
- **Schema Versioning** — Initial database schema version tracked through `PRAGMA user_version`.
- **Property Validation** — `PropertyValidator` checks property details, optional floor area, purchase date, and monetary amounts.
- **Property Repository** — `PropertyRepository` supports creating, reading, updating, and deleting properties in SQLite. Foreign keys protect properties with linked records from deletion.
- **Property Service** — `PropertyService` validates properties before creating or updating them and delegates storage and retrieval to `PropertyRepository`.

### Rental contracts

`RentalContract` mirrors the existing `RentalContracts` table. It stores the tenant name on the contract. `RentalContractValidator.Validate` returns all field errors without opening a database connection.

- The property ID must be positive and the tenant name must contain at least one non-whitespace character.
- The start and planned end dates are required. A contract may start and end on the same day. If supplied, the actual end date must fall within that interval, including both endpoints.
- Monthly rent is stored in cents and must be positive. The rent due day ranges from 1 to 31.

`RentalContractRepository` uses parameterized SQLite commands. Dates are stored as ISO text (`yyyy-MM-dd`). An unspecified actual end date is stored as SQL `NULL`.

- `Insert` returns the generated contract ID. `GetById` returns `null` if the contract is missing.
- `GetAll` and `GetByPropertyId` return contracts in descending ID order. The property filter includes the full contract history.
- `Update` and `Delete` return `false` for a missing ID. SQLite constraint violations propagate as `SqliteException`. A linked rent payment prevents deletion of its contract.

`RentalContractService` validates creation and edits before opening a connection. A `RentalContractValidationException` exposes the validation messages through `Errors`. The service also supports querying contracts by ID or property, listing all contracts, and deleting records subject to SQLite constraints.

#### Closing a contract

Call `Close(id, actualEndDate)` to record the end of an existing contract. The date must fall between the start and planned end dates, inclusive. Closing changes only the actual end date, preserving the planned end, rent and linked payments.

- Closing a missing contract returns `false`. Repeating a closure with the same date succeeds without changing the record.
- A different valid closure date raises `InvalidOperationException`. A regular service update must match the stored actual end date, preventing an outdated edit from reopening a closed contract.
- SQLite enforces property references and checks for overlapping contracts. Database errors propagate to the caller.

#### Contract dates and property sales

SQLite checks inserts and updates against the other records for the same property. Both rental dates are inclusive. The last rental day is the actual end date when recorded, otherwise the planned end date.

- Contracts for one property cannot share a day. Different properties may have contracts covering the same dates.
- A sale must fall after the last rental day of every contract, including future contracts. Historical contracts can be recorded after a sale if they ended before the sale date.
- For example, if the only contract ends early on June 10, the earliest date for a new rental or a sale is June 11.

#### Browsing contracts

Open **Contracts** in the sidebar for the full list, or select a row in **Properties** and choose **Contracts** for that property's history. Combine the property and status filters or choose **Reset filters** to restore the full list. The screen is read-only.

`RentalContractStatusResolver` uses the local date supplied by the view when it loads or filters the list. Status is never stored in SQLite.

- **Upcoming** applies before the start date.
- **Active** includes the start and the last rental day. An actual end date takes precedence over the planned end.
- **Closed** applies after the actual end date.
- **Expired** applies after the planned end when no actual end date is recorded.

### Properties

The list shows the most recently added properties first. Editing a property keeps its position and selection. A dash in the area column means that no floor area was recorded. Dates use `dd/MM/yyyy`, and monetary values are stored as integer cents and displayed in euros.

#### Adding a property

Open **Properties** and select **+ Add property**. Enter the property type, address, city, purchase date, purchase price, acquisition costs, and expected monthly rent. Floor area is optional. Enter amounts in euros using a decimal comma and no thousands separators (for example, `125000,50`).

Select **Save** to add the property. The list reloads with the newest entry first. **Cancel** closes the dialog without saving.

#### Editing and deleting properties

Select a row and choose **Edit** to load the latest property details. **Save** refreshes the list and keeps the edited property selected. If validation fails, the dialog stays open so you can correct the input.

Choose **Delete** to review the ID, address, city, and property type. **Cancel** is the default. **Delete property** permanently removes the selected record only if no related records prevent deletion. If an entry no longer exists, the screen refreshes and explains what happened.


---

## 🧠 How It Works

The planned workflow for the first release is as follows.

1. Register a property and its acquisition details.
2. Add tenant information and create a rental contract.
3. Generate monthly rent obligations based on the contract.
4. Record received payments and identify outstanding rent.
5. Track maintenance activities and operating expenses.
6. Monitor deadlines and review portfolio performance.
7. Record property sales while preserving financial history.

The database schema links contracts, payments, expenses, and maintenance records to the relevant property.

The application stores data in a local **SQLite database**. Financial calculations are planned.

Properties will be classified automatically as occupied, vacant, or sold based on their contracts and sale records.

The system is designed to preserve historical data and provide a clear overview of both active investments and completed property sales.

---

## 🧮 Financial Calculations

The application is designed to evaluate the financial performance of individual properties and the overall portfolio.

The **Total Initial Investment** includes both the purchase price and acquisition costs:

`Initial Investment = Purchase Price + Acquisition Costs`

The **Net Rental Income** is calculated from actual rental income and operating expenses:

`Net Rental Income = Rent Collected - Operating Expenses`

For sold properties, the investment result also considers the sale proceeds and selling costs:

`Net Result = Rent Collected - Operating Expenses + Sale Price - Selling Costs - Initial Investment`

Financial calculations will distinguish historical opening balances from detailed transactions recorded after the monitoring start date.

Rental income will be attributed to the actual payment date, allowing outstanding payments to be recorded even after a rental contract ends or a property is sold.

The first release focuses on **simplified, cash-based investment analysis** rather than complete tax or accounting management.

---

## 📁 Project Structure

The project follows a modular structure organized by responsibility:

```text


property_portfolio_manager/
│
├── .gitignore
├── LICENSE
├── README.md
├── property_portfolio_manager.slnx
│
├── property_portfolio_manager.Tests/
│   ├── property_portfolio_manager.Tests.csproj
│   ├── MSTestSettings.cs
│   ├── PropertyRepositoryTests.cs
│   ├── PropertyServiceTests.cs
│   ├── PropertyTestData.cs
│   ├── PropertyValidatorTests.cs
│   ├── RentalContractRepositoryTests.cs
│   ├── RentalContractServiceTests.cs
│   ├── RentalContractStatusResolverTests.cs
│   ├── RentalContractTestData.cs
│   ├── RentalContractTriggerTests.cs
│   └── RentalContractValidatorTests.cs
│
└── property_portfolio_manager/
    │
    ├── property_portfolio_manager.csproj
    ├── Program.cs
    │
    ├── Data/
    │   ├── Repositories/
    │   │   ├── PropertyRepository.cs
    │   │   └── RentalContractRepository.cs
    │   ├── DatabasePaths.cs
    │   ├── DatabaseConnectionFactory.cs
    │   ├── DatabaseInitializer.cs
    │   └── DatabaseSchema.cs
    │
    ├── Models/
    │   ├── Property.cs
    │   ├── PropertyType.cs
    │   ├── RentalContract.cs
    │   └── RentalContractStatus.cs
    │
    ├── Presentation/
    │   ├── Controls/
    │   ├── Forms/
    │   │   ├── MainForm.cs
    │   │   └── PropertyDialog.cs
    │   └── Views/
    │       ├── ContractsView.cs
    │       ├── DashboardView.cs
    │       ├── PortfolioGrid.cs
    │       ├── PropertiesView.cs
    │       ├── PaymentsView.cs
    │       ├── MaintenanceView.cs
    │       ├── DeadlinesView.cs
    │       └── PerformanceView.cs
    │
    └── Services/
        ├── PropertyService.cs
        ├── PropertyValidationException.cs
        ├── PropertyValidator.cs
        ├── RentalContractService.cs
        ├── RentalContractStatusResolver.cs
        ├── RentalContractValidationException.cs
        └── RentalContractValidator.cs


```

`PropertyService` receives a repository through its constructor. Its methods distinguish the following outcomes.

- `Create` returns the generated ID. Invalid input to `Create` or `Update` raises a `PropertyValidationException` with all validation messages in `Errors` before any database access.
- `GetById` returns `null` for a missing ID. `GetAll` returns properties in descending ID order.
- `Update` and `Delete` return `false` for a missing record. SQLite failures, including foreign key violations, propagate as `SqliteException` with their original error codes.

Windows Forms Designer and resource files are omitted from the diagram for readability. The SQLite database is stored separately in the user's local application data directory, outside the Git repository.

This separation aims to keep the codebase clean, maintainable, and easier to navigate and extend.

---

## 🚀 Getting Started

### Requirements

- Windows
- Visual Studio 2026 with .NET desktop development support
- .NET 10 SDK
- Git (optional, for cloning the repository)

Clone the repository:

```bash
git clone https://github.com/antonio-m23/property_portfolio_manager.git
cd property_portfolio_manager
```


Open `property_portfolio_manager.slnx` in Visual Studio 2026.

Build and run the application using Visual Studio, or press `Ctrl + F5` to start without debugging.

Alternatively, from the repository root, use the .NET CLI:

```bash
dotnet restore
dotnet build
dotnet run --project property_portfolio_manager/property_portfolio_manager.csproj
```

### Local Database

The application automatically creates and initializes a local SQLite database on its first launch.

The database is stored at:

```text
%LOCALAPPDATA%\PropertyPortfolioManager\portfolio.db
```

The initial schema includes eight relational tables, five indexes, and six integrity triggers.

The database is stored outside the project directory and is not included in the Git repository.

**Properties** supports editing and **Contracts** supports read-only browsing. The other five screens currently provide navigation only. Expected monthly rent is a planning value. It does not record a payment or establish occupancy.

---


## 🧪 Testing

Run the MSTest suite from the repository root on Windows.

```powershell
dotnet test property_portfolio_manager.Tests/property_portfolio_manager.Tests.csproj
```

- **Property validation tests** cover valid and invalid properties, optional area, monetary limits, and multiple errors.
- **Rental contract status tests** cover inclusive dates, early closure, leap day and single-day contracts.
- **Rental contract validation tests** cover property IDs, tenant names, required dates, optional end dates, inclusive boundaries, rent amounts, due days, and multiple errors.
- **Property repository tests** cover SQLite CRUD, missing IDs, result ordering, SQL NULL values, CHECK constraints, and deletion of a property with a linked contract.
- **Rental contract repository tests** cover SQLite CRUD, filtering by property, ordering, date and cent values, missing IDs, rejected writes, and protection of contracts with linked payments.
- **Property service tests** check validation before database access, successful operations, missing records, restricted deletion, and database errors.
- **Rental contract service tests** cover validation, queries, updates, closure dates, repeated closure, stale edits, missing records, linked payments, and database errors.

The SQLite integration tests in `RentalContractTriggerTests` exercise all six contract and sale triggers. Each rejected write is checked for the expected trigger error, unchanged contract and sale data, and valid foreign keys.

The MSTest suite uses isolated in-memory databases for SQLite tests. A connection stays open when multiple calls need to share data within a test. These tests never open the user's database.

### Property management regression checks

The following Windows Forms checks ran separately from MSTest using synthetic records and isolated databases.

- **Contracts in memory** — Verified property navigation, duplicate addresses, combined filters, reset, all four statuses, date and currency formatting, empty results and database errors.
- **In memory** — Verified creation, validation, editing, cancellation, selection after refresh, missing records, storage errors, and deletion. SQLite blocked deletion of a property linked to a rental contract.
- **Across restarts** — A test build used a temporary SQLite file and the application startup code. Four separate launches verified the following sequence.

| Launch | Action | Verified result |
| --- | --- | --- |
| 1 | Save a property without a floor area | The new row appears immediately. |
| 2 | Reopen and edit the property | The ID, date, optional area and cent amounts survived the restart. The edit saved successfully. |
| 3 | Reopen, cancel deletion, then confirm deletion | The updated city, area and price persisted. Only confirmation removed the record. |
| 4 | Reopen the list | The list and the database both remain empty. |

SQLite integrity and foreign key checks passed on each launch. The external UI checks are outside the repository and are not run by `dotnet test`. A normal application launch uses the local database described above.

### Application and database checks

- **Build Verification** — Successfully compiled for `net10.0-windows` using `dotnet build`.
- **Application Startup** — Verified that the Windows Forms application launches successfully.
- **Navigation Testing** — Verified navigation between all seven application sections, including page switching, header updates, and active button highlighting.
- **SQLite Initialization** — Verified automatic database creation and successful initialization across multiple application launches.
- **Database Schema Verification** — Confirmed schema version 1, eight relational tables, five application indexes, and six integrity triggers.
- **Referential Integrity** — Verified `PRAGMA foreign_key_check` and confirmed that SQLite rejects a rental contract referencing a nonexistent property.
- **Transaction Rollback** — Confirmed that the foreign key validation test did not persist test data.

### Planned Tests

Future automated coverage will include the following areas.

- Creating, editing, closing and deleting rental contracts in Windows Forms.
- Monthly rent generation and duplicate payment prevention.
- Maintenance and expense consistency.
- Property sale workflows and financial history after a sale.
- Financial calculations, investment recovery, and portfolio performance.
- Schema initialization and future database migrations.

---

## 🛠️ Technologies

- **C#** — Core programming language
- **.NET 10** — Application framework
- **Windows Forms** — Desktop graphical user interface and navigation
- **SQLite** — Local relational database with schema versioning and integrity constraints
- **Microsoft.Data.Sqlite (10.0.15)** — ADO.NET provider for SQLite connections and database operations
- **MSTest** — Unit and integration testing
- **Visual Studio 2026** — Development environment
- **Git & GitHub** — Version control and project hosting

---

## 🔮 Future Improvements

Possible future improvements include:

- Adding interactive financial charts and investment trends
- Introducing calendar views for deadlines and rental payments
- Implementing a Kanban board for maintenance management
- Supporting customizable expense categories
- Adding a dark theme and alternative property card views
- Introducing desktop notifications for important deadlines
- Supporting partial rental payments and more flexible payment schedules
- Expanding financial forecasting and investment analysis

These features are outside the initial release scope and may be considered after the core application is completed.

---

## 📄 License

This project is licensed under the MIT License.

See the [LICENSE](LICENSE) file for details.