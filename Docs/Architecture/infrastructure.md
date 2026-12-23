# Public works

Use Public works in the presidential journal or Works in a hosted office. Construction costs are paid upfront. National projects advance with recorded play across elections. Local play synchronizes at checkpoints, so the display can lag by up to five minutes during normal play. Hosted offices ignore gaps longer than ten seconds between activity updates. Existing saves retain contract deadlines.

| Active hours | Investment |
| ---: | --- |
| 2 | Local road repairs |
| 4 | Preventive utility maintenance |
| 12 | Community school |
| 16 | Highway widening after road delivery |
| 18 | Safe drinking water |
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
