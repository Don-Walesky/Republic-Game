# Public works

Use Public works in the presidential journal or Works in a hosted office. Construction costs are paid upfront. National projects advance with recorded play across elections. Local play synchronizes at checkpoints, so the display can lag by up to five minutes during normal play. Hosted offices ignore gaps longer than ten seconds between activity updates. Existing saves retain contract deadlines.

| Active hours | Investment |
| ---: | --- |
| 2 | Local road repairs |
| 4 | Preventive utility maintenance |
| 12 | Community school |
| 16 | Highway widening after road delivery |
| 18 | Safe drinking water |
| 20 | Affordable housing for 120,000 urban residents |
| 22 | Emergency wards after hospital delivery |
| 24 | National roads |
| 30 | Grid upgrade after power plant delivery |
| 32 | Cleaner equipment after refinery delivery |
| 36 | Terminal expansion after port delivery |
| 40 | Cargo terminal after airport delivery |
| 48 | University, hospital, mine, irrigation dam, investigative bureau |
| 60 | Refinery, economic zone, renewable energy, supercomputer |
| 72 | High-speed rail, power plant |
| 78 | International airport |
| 84 | Deepwater port |
| 120 | Legacy rail and port corridor after port delivery |

The six upgrades and the legacy corridor can each be commissioned once per country. Multiple independent projects may run together. Each quote holds the rest of the economy constant. Other decisions and deliveries can change the eventual totals.

## National accounts

The catalogue in NationalAccounts.cs sets each project's annual GDP contribution as a share of its paid cost. Treasury spending alone adds no output. Completion also changes health and education access, unemployment in percentage points and life expectancy in years. Simulated HDI uses health access, education access and log output per resident. A mine or refinery may raise GDP while harming health. Cleaner refining equipment can offset some harm.

The national accounts model starts at 28% unemployment and 64 years of life expectancy when these fields are absent. These values and per-project changes are game design assumptions. They are independent of the separate government simulation. A R25,000 road repair adds R1,500 annual GDP, reduces unemployment by 0.01 percentage points and adds 0.01 years to life expectancy. Repeated projects currently use fixed returns, so long campaigns need balance testing.

District petitions have separate host-clock deadlines. Temporary repairs take two hours and permanent work takes six. Hearings remain available during construction. The citizen report waits until the contract deadline. Unrest can delay delivery. These contracts affect local political outcomes and infrastructure condition separately from national investment forecasts.

## Operational life

Public works and hosted Works use the same asset records. Maintenance starts disabled. Each delivered national asset has its own twelve-hour active-play cycle from completion. Older assets get their first deadline twelve hours after their first new checkpoint. Automatic service costs 1% of the original contract price per cycle. The treasury pays in deadline order. An uncovered or unaffordable cycle reduces condition by ten points and removes the corresponding share of the asset's annual GDP. The plan stops at zero. Other historic benefits such as educational access stay in place.

Restoration costs two service fees per missed ten points. It restores the lost output without awarding completion effects again. Switching plans and restoring condition preserve the next deadline. A R25,000 repair therefore costs R250 to maintain, loses R150 of annual output per missed cycle and costs R500 to restore after one miss.

At award, corruption of at least 50 or a connected tender adds 25% to construction time for catalogue contracts. Replacement costs 1% and removes two corruption points. Replacement is available before the original deadline. Abandonment ends an active national contract immediately, forfeits the entire investment and costs two approval points. A new contract starts from scratch. District petitions retain separate delivery rules.

## Infrastructure dashboard

Open Public works and choose Infrastructure dashboard, or select Infrastructure in an online office. The register covers national contracts. District petitions and private investments use separate records. All six districts share one national treasury.

New contracts go to the district with the fewest operating and active national projects combined. Ties use district order. Players may relocate an active contract once. Expansions inherit the latest completed parent project's location. Earlier contracts without site or builder records appear as unassigned or unrecorded. Three fictional contractors receive new awards in rotation. The register tracks original awards, deliveries, invoice delays, replacements and abandonment.

The maintenance budget shows each twelve-hour cycle and the next two cycles of scheduled payments. Restoration and abandoned site clearance are separate optional costs. An appointed Infrastructure minister proposes a combined maintenance plan when two or more operational assets lack coverage. The player must authorize it. Service shortages mean no functioning facility of that category in the national catalogue. These counts do not estimate population demand or private provision.

### Public accountability

* At 70% condition or lower a resident petitions for service, reducing district trust by three points once per incident. Restoration closes the petition and recovers trust.
* The public accounts committee demands clearance of each abandoned site. Clearance costs 2% of contract value and resolves the inquiry. It cannot restore the investment.
* The opposition challenges a gap of more than two operating projects between the best-served and least-served districts. Each excess project costs one point of incumbent support at the ballot.
* Each unresolved site also costs one point. The combined infrastructure penalty is capped at four points per election. District trust is evaluated separately. Dashboard projections update after changes and carry no extra penalties for viewing the report.

## Concurrent commissioning

Public works and hosted Works offer a single start and a two-site order for repeatable projects. A player may place further orders while other sites are active. Different types can run simultaneously. Minister requirements apply to every order. No changes were made to cabinet appointments. The investigative bureau, upgrades and legacy corridor retain single commissioning rules.

The office checks the full cost before withdrawing once. Every site gets a new contract ID, a district, a contractor, its own remaining time and separate maintenance. A two-site order opens both projects at the same playing second. Local additional orders include the project list revision to reject stale confirmations. Hosted orders use the office action revision and receipt replay protection. Existing low-level single-project APIs still reject accidental duplicate starts.
