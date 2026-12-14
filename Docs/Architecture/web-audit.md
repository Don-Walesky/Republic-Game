# Republic | Web architecture and product audit

14 December 2026 · feature/living-presidency · baseline 5324da4

**A promise made in the office should become a story abroad, a vote at home and a fact in the national record.** Lead with the personal cost of governing. Keep the machinery of the simulation available behind each decision.

## Scope and confidence

[Inventory](web-inventory.csv) counts 550 C#, GDScript and JavaScript module files under src, tests, client/godot and client/web, excluding generated build directories. The last four columns count textual indicators of OS access, wall time, empty catch blocks and network types. They can include comments and omit indirect calls. Use them for triage. Manual review focused on the presidential bridge, office, campaign promise, reserve accounting, shared host and save formats. Other subsystems received structural scanning and suite coverage where available. Archived engines, generated artifacts and a complete Godot playthrough were outside this pass.

## Implementation follow-up

The inventory and findings below describe the initial audit. The existing Godot client remains the active interface. Subsequent changes reduced PresidentialDeskBridge from 13,436 to 5,081 lines. Its public entry points delegate 37 decisions to campaign, onboarding, domestic, debt, election, monetary policy and international services. PresidentialRequestRouter owns file dispatch and the request lock. The remaining bridge still owns export, save helpers and several policy actions.

Country.History stores presidential terms and national events. Legacy saves start with empty history. An unknown incumbent uses the party leader label with an unknown start date. A winning party can bring a previous president back. The country remains owned by the same account. National elections change the ruling party and presidency. The existing bridge vacates selected cabinet portfolios on turnover. PresidentialDeskSnapshot adds current_president, presidential_terms and the latest 100 national_history events. The full archive remains in the save.

The shared event publisher produces RGNN reports and press briefings for elections, cabinet changes, road deadlines, central bank decisions and bilateral trade. Reserve injections cost two loyalty points on a 100-point scale for an appointed finance minister. Reserve accumulation restores two. Transparent domestic trade decisions add two and opaque deals subtract three. Shared-world spot deals add one for each nation's appointed finance minister. These are provisional balancing choices.

### Multiplayer integration

1. Bind player IDs with TryClaimCountry before RegisterCountry. Register the simulation's Country objects on the host so inventories and treasuries participate in settlement. Restore saved nations through LoadWorld on restart. Snapshot-only peers lack inventories.
2. Use SendDiplomacyAsync with Recognized, Unrecognized, Sanctioned or AllianceOffered. A mutual offer establishes an alliance. A sanction from either side blocks bilateral settlement until withdrawn. Alliances record political status only.
3. Use SendFlexibleTradeAsync for a spot offer. Listen on OnFlexibleTradeReceived. The other party sends the received revision with accept_flexible_trade or reject_flexible_trade, or submits countered terms. Positive payment flows from proposer to recipient. Negative payment flows back. Both inventory legs and payment are checked under the shared save lock. Recurring multiplayer contracts are declined until delivery cycles are implemented.
4. Listen on OnBulletinReceived for RGNN coverage. Reconnecting clients receive up to 50 recent stories and existing flexible trades. The host saves registered countries, diplomacy, balances, deals and bulletins. Transport remains the existing .NET TCP protocol. A public browser gateway, authenticated sessions, durable transaction receipts and new Godot screens are outside this change.

Verification included 969 .NET tests, including a two-client loopback trade, and isolated Godot 4.7.2 economy, multiplayer, campaign election and press suites. The Godot checks exercise existing client contracts. The loopback test exercises settlement and broadcast independently.

## Original findings in release order

| Priority | Evidence and consequence | Change or acceptance test |
|---|---|---|
| P0 | ExecutiveOffice.gd reads and polls local state around lines 2773 and 4793. RepublicHost.Start opens a TCP listener. A browser cannot join that session directly. | Keep the host private. Introduce an HTTPS command adapter with authenticated player identity and a WebSocket projection stream. Two browser sessions must observe the same signed deal after reconnect. |
| P0 | RepublicHost.SaveWorld persisted ordinary proposals but dropped flexible agreements. The counter path could replace agreement identity and an old object could be processed after replacement. | Added an optional list to version 1, checked parties, identity, revision and current record, and made initial insertion atomic. Existing saves load with an empty list. Previously omitted deals cannot be recovered. Test covers restart, counter, settlement and restart. |
| P0 | CountryCentralBank moved funds before checking representability at both ends. | Guard both balances and cumulative overflow before mutation. Added extreme-value tests. Double arithmetic still rounds. Move monetary balances to bounded integer minor units with explicit migration fixtures before a public economy. |
| P0 | AcceptFlexibleTrade moves currency. Acceptance alone does not prove delivery of goods. Per-offer locking cannot serialize unrelated offers spending the same balance. SaveWorld writes after mutation. | Route trades through one world writer. Commit inventories, balances, decision receipt and news event together. Test simultaneous spending, failure during commit and replay after process termination. Block recurring offers until delivery and default rules run on the host. |
| P1 | SaveGameManager saves workspace, narrative and tasks. SharedWorldSaveData stores smaller country summaries and balances. CountrySnapshot formats approval and taxes as strings. The shared format lacks a presidential succession ledger. | Preserve numeric values with units in a versioned world schema. Test that loss of office transfers authority while projects, treaties, liabilities and former presidents survive. |
| P1 | PresidentialDeskBridge.cs has 13,436 lines, ExecutiveOffice.gd 9,492 and Country.cs 3,730. The bridge mixes file access, policy mutation, clock advancement and result presentation. | Extract reserve commands first. Run the existing bridge and HTTP adapter through the same handler and compare receipts. Split office views by agenda, people, news and history. Keep the Godot client working through migration. |
| P1 | Country.cs uses elapsed UTC near line 3721. RuralRoadCommitment.Advance accepts simulation time. The bridge retains only 128 recent reserve IDs. | Separate real-time scheduling from simulation ticks. Persist receipts by world, actor and request ID with payload fingerprint. Replay a delayed request after 129 later transfers and assert no further movement. Test pause and accelerated time. |
| P2 | The offline scenario uses a local, editable decision log, a static art asset and scripted world responses. | Keep it as a teaching/demo fixture. Version the scenario when changing outcomes. Never import browser balances, purchases or scores into a shared world. Check mobile layout, keyboard operation, screen readers and translation length before release. |

## Target design

Keep a modular .NET application with one serial command queue per world. A browser submits a decision ID, expected world revision, request ID and parameters. Resolve the player and country from the session. Reject stale decisions with the current agenda. Persist accepted events and receipts in a transaction before publishing projections. Resume streams from the last sequence number and send a snapshot on gaps. Give private cabinet advice and public RGNN coverage separate projections. Keep checkout and cosmetic ownership outside the simulation.

| Experience | Playable in The Strait Crisis | Shared-world milestone |
|---|---|---|
| The Presidency | A five-decision briefing at the illustrated desk | Ministers prioritize expiring business and explain the cost of delay |
| Living Political Personalities | Bello remembers decisions and may refuse an endorsement. Lau, Okafor and Sen pursue distinct interests | Persist ambitions, relationships, appointments and succession across administrations |
| Republic Global News Network | A headline follows each decision and remains in the archive | Publish verified events with source nation, date and correction history. Show the importing country's perspective too |
| Living Global Economy | Roads improve grain export returns. Fuel dependence increases sanctions costs | Track production, contracts, transport, inventory and shortages across player nations |
| Political Survival | Reform can remove Vale in a two-candidate election. A tie favours the challenger | Use constituency results and published election rules. Transfer power and allow an opposition career |
| International Power and Diplomacy | Summit settlement or reciprocal sanctions | Player counteroffers, alliances, expiry, breach and negotiated removal of sanctions |
| National Legacy | Local replay archive with decisions, approval changes and outcomes | Durable server records of terms, achievements, crises and development with exportable timelines |

## Free access and optional purchases

Republic is free for everyone, including classrooms. All players have access to the same game, institutions and national development paths. There are no paid editions, subscriptions or classroom fees. Revenue comes only from minimal web advertising and optional in-game purchases.

The existing Godot executive office remains the product interface. Keep its scenes, controls and navigation intact. Extend the existing project, treasury and approval systems incrementally. The separate browser scenario is an offline experiment. Its sandbox-only store and election-point bonus do not define the live game.

### Proposed offers for ordinary play

| Offer | Benefit | Proposed protection for free players |
|---|---|---|
| Countdown reduction | Shorten the remaining time on an eligible construction project | Limit reductions per project. Keep elections, treaties and other shared deadlines on the same clock for everyone |
| REPU pack | Credit the national treasury in the existing currency | Cap total paid inflows per nation over a rolling period. Track their effect on prices and trade |
| Building purchase | Fund an eligible building through the existing development system | Preserve land, prerequisites, upkeep and the regular free construction route |
| Development boost | Temporarily improve project throughput | Show start, expiry and affected projects. Prevent overlapping boosts from multiplying |
| Government goodwill | Temporarily cushion declines in public approval | Keep underlying opinion visible and evolving. Show the effective rating and expiry. Avoid direct vote purchases or guaranteed wins |
| Personalization | Office finishes, national colours and ceremonial items | Keep appearance independent of national statistics |

For playtesting, compare approval before, during and after a crisis with and without goodwill. Carry underlying losses through expiry so renewal cannot erase political history. Test repeated purchases, reconnects, save restoration and simultaneous redemption. Treat limits and durations as balance proposals until tested.

Use a single unobtrusive web placement outside the Godot game surface on a lobby or post-session page. AdSense is a candidate. Keep decisions, election results and RGNN stories clear of advertising. A failed or blocked ad must never prevent play.

Before enabling payment, have the server verify each receipt, apply each benefit once, record its source and handle refunds. Use authoritative simulation time for expiry. Measure net advertising and optional purchase revenue against hosting, moderation and support costs. Monitor differences in growth, election outcomes and retention between spending and non-spending players.

For free classroom sessions, assign cabinet, press, opposition and trading partner roles. Replay the same crisis while changing one road decision. Compare fiscal cost, export returns, sanctions exposure and election margin.

## Verification

From the checkout root, run `dotnet test tests/Republic.Core.Tests` and `node --test client/web/term.test.mjs`. Serve with `python -m http.server 8765 --bind 127.0.0.1 --directory client` and open [the office](http://127.0.0.1:8765/web/). The parent client directory supplies existing office art.

964 .NET tests passed. Node exercised 32 paths across eight cosmetic sets and checked boost restrictions. A headless Chrome smoke check selected sandbox credit, finished a term and verified the election and archive after refresh. No public deployment, payment processing, live multiplayer load test or institutional pilot was performed.
