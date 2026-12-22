# Country data audit

These figures come from the game simulation. The audited paths have no external country statistics feed.

| Display | Source and conversion |
| --- | --- |
| Desktop | PresidentialDeskBridge creates PresidentialDeskSnapshot from Country. ExecutiveOffice.gd reads its JSON fields. |
| Output and per capita GDP | Country.GDP and profile population via NationalAccounts. Per capita GDP requires positive population. |
| Approval and stability | NationalDashboard formats percentage points directly. State capacity uses a fraction. |
| Tax receipts and national yield | Latest fiscal report and yield snapshot respectively, matched by country ID. Missing reports are unavailable. |
| Budget | QuarterlyForecast estimates taxes on 15% and 10% of GDP at income and corporate rates, tariffs on quarterly imports, accepted business contributions and additional revenue. Outlays include ministry spending and debt service. |
| Debt | AssessForReport recalculates ratios from current output and projected revenue on a copy. |
| Markets and initiatives | Stock sector points and percentage changes come from StockMarket. Revenue cards use the supplied setup cost and quarterly boost. |
| Projects | Active country project progress uses recorded playing time when available and the legacy calendar otherwise. |
| Browser | OnlineOffice.gd polls GET /api/office for the signed-in country. It shows a smaller set including treasury, approval, strength and decisions. |

## Limits

BudgetService settlement uses positive trade balance for tariffs and does not include all forecast adjustments. A forecast cannot reconcile posted cash on its own. Browser office ticks advance time and unrest checks without running the full economic cycle. Desktop snapshot creation can refresh assessments and proposals. Audit saved state separately when comparing consecutive reads.

## Reproduce

Set REPUBLIC_REPORT_FIXTURE to an absolute writable JSON filename and run dotnet test tests/Republic.Core.Tests -c Release --filter FullyQualifiedName~CountryReportingTests. Pass that same file to Godot with `--headless --path client/godot --script res://test_country_reporting.gd -- <file>`. Require the pass marker and no script errors. Run `node Tools/test-office.mjs 20261222` after a Release build for five-player decision and restart checks.
