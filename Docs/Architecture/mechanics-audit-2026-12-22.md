# Republic mechanics audit | 22 December 2026

Reviewed feature/republic-living-world at 3518ac0. This is a gameplay review. No balance changes were applied. Paths below are relative to the repository root. Core paths start in src/Republic.Core.

## Priority findings

### 1. High | Hosted decisions reward creating an avoidable crisis

Reproduced with five new, isolated offices on the same server. Each began with R100m and 38 approval. Submit oil decisions first, allow a server observation of unrest, then settle the assembly or relief choices before the disclosure and border decisions. Wait five seconds after the last decision and read each office.

| Oil and follow-up | Leak | Border | Final cash | Approval | Active unrest |
| --- | --- | --- | ---: | ---: | --- |
| Nationalize, regulate | Disclose | Mediate | R600m | 73 | None |
| Nationalize, expedite | Disclose | Mediate | R750m | 68 | None |
| Auction, fund relief | Disclose | Mediate | R1,250m | 68 | None |
| Auction, skip relief | Disclose | Mediate | R1,300m | 53 | None |
| Auction, skip relief | Seal | Deploy | R1,250m | 23 | Critical |

Auction drops approval to 33, below the 35 threshold. Relief costs R50m and adds 15 points, returning to the same 48 as nationalization. Even the R150m expedited assembly payment leaves a R500m gap. Regulating still offers the highest approval in this comparison. A player who discloses before the server observes the drop can miss the relief opportunity altogether.

The hosted choice processor settles only cash and approval. Disclosing beats sealing by 25 approval points at equal cost. Mediation saves R50m and gains five points over deployment. The intelligence, deterrence and alert-level consequences in the catalogue have no corresponding state changes here.

Recommendation. Make crisis eligibility deterministic across decision ordering and host polling. Give the contracts distinct future revenue or governance consequences and model the advertised security effects. Test all choice orders, including two submissions between clock observations. Preserve refunds, retry safety and the zero-cash path.

Evidence in Narrative/Services/StoryCatalogue.cs, Networking/RepublicHost.Narrative.cs and Networking/RepublicHost.Office.cs.

### 2. High | Hosted play runs out of decisions and cannot reach the local career loop

The hosted API exposes login, logout, office, decision, clock and health. Provisioning starts the player as incumbent. The local router exposes campaign, cabinet, laws, diplomacy and other commands. A local implementation does not establish that the hosted player can reach it. Four of five offices above had no pending decisions at the observation point. The fifth had only relief.

The host uses elapsed seconds since the shared launch epoch for the 10, 15 and 25 second story prerequisites. Test 4's unrest started at tick 79104 on a newly created test world. A newly provisioned country can receive the whole opening set together. District petitions instead use country age. The first petition waits 60 seconds, hearings and reports each wait five minutes after an answer, and a new round waits 24 hours after the report. After 15 minutes an ignored petition gains a temporary repair option. Ignored hearings and reports can block new rounds indefinitely.

Recommendation. Define the intended hosted playtest scope, separate world events from country-age onboarding and expose the existing appointment, governance and election rules through authenticated host commands. Test a late join, a new office, an idle president and a returning opposition player. Measure decisions available through the first hour.

Evidence in src/Republic.Server/Program.cs, src/Republic.Server/OfficeWorld.cs, Client/PresidentialRequestRouter.cs and Narrative/Services/ConstituencyAgenda.cs.

### 3. High | District work can be declared complete without delivery

The report branches on the earlier fund, temporary or defer receipt. A funded contract is reported complete after the hearing regardless of project status. No construction, contractor performance or infrastructure update is required. The infrastructure minister discount is also unreachable in the standard hosted founding flow without a way to appoint one.

Recommendation. Link petitions to project IDs and verify completion before reporting results. Exercise delayed projects, insufficient funds, a reshuffle, failure and restart between phases. Keep the existing receipt for deduplication.

### 4. Medium | Two committee appointments guarantee a legislative majority in the local model

ParliamentaryChamber starts with 48 ruling seats and requires 51. The first two lawmakers carry two seats and one seat. CourtLawmaker accepts committee chairs for each at one happiness point apiece, with no cash cost, vacancy check or loyalty test. Members have different stances and loyalty scores but those values do not affect this decision. This is a model-level finding. The complete UI sequence was not replayed.

Recommendation. Tie chairs to available committees, evaluate loyalty and constituency interests, and expose the reasons for refusals. Test seat conservation, repeated offers, coalition loss and an exhausted chair pool.

Evidence in Legislature/Models/ParliamentaryChamber.cs and Client/PresidentialDeskBridge.cs.

### 5. Medium | Election and economic clocks have different player costs

ElectoralCareer.Period and the journal explicitly specify 5,000 hours of active play between recurring elections. At two hours per day this is 2,500 days, about 6.8 years. This is distinct from the initial campaign election. CivicEconomy uses calendar days for gifts and overseas settlement. The period is intentional in code and needs a design decision before changing it.

Recommendation. Decide how soon ordinary players should experience losing office and governing again. Provide an accelerated test season with the same election rules. Test idle time, save restoration and the opposition transition.

Evidence in World/Models/ElectoralCareer.cs, World/Models/CivicEconomy.cs, client/godot/PlayingTime.gd and client/godot/PresidentialJournal.gd.

### 6. Medium | Overseas returns depend on list order

CivicEconomy.Profit computes 1.5%, 2% or 2.5% from the market index modulo three. The journal duplicates the calculation. Moving the same market between positions zero and two changes the quoted daily profit on R1m from R15,000 to R25,000. This is a calculation review, not an observed reorder in production.

Recommendation. Base returns on durable market attributes. Return one authoritative quote to the UI and test that reordering markets preserves the result.

## Verification and limits

- Release build with existing restored dependencies passed with zero errors or warnings. The .NET 8 test suite passed 1,023 tests, zero skipped.
- Tools/test-office.mjs with seed 20261222 passed five-player isolation, duplicate submissions, invalid choices, crisis ownership, clock delivery, restart and restored balances. The local batch took 95 ms. This does not measure production capacity.
- The additional five-path comparison used the same temporary-world HTTP harness. The table records the substitutions and order. It is an audit experiment, separate from the automated test count.
- The installed server runtime lacked ASP.NET Core 8. Both HTTP runs used DOTNET_ROLL_FORWARD=Major with ASP.NET Core 10. Recheck on the target runtime before deployment.
- This review did not simulate a full 5,000-hour term or exhaustively play military, intelligence, every ministry, bilateral trades or every multiplayer interaction. No production world was modified.

## Phase 1 follow-up | 22 December 2026

Replaying the same five paths after rebalancing produced the following results. All five ended without active unrest. The separate five-player restart test also passed.

| Strategy | Cash | Approval |
| --- | ---: | ---: |
| Nationalize, regulate, disclose, mediate | R122m | 59 |
| Nationalize, expedite, disclose, mediate | R147m | 54 |
| Auction, relief, disclose, mediate | R157m | 49 |
| Auction, disclose, mediate | R187m | 39 |
| Auction, seal, deploy | R145m | 38 |

These values are initial tuning choices. No historical receipts were repriced. Relief opens on the crossing below 35 and is unavailable once support has recovered. Deployment and inquiry outcomes model cash and public response only. Security readiness is outside this change.

Temporary repairs take three minutes and permanent contracts take ten. At delivery, approval below 35 holds up acceptance until order returns. Permanent work adds two points of infrastructure condition up to 100. A contract without a completion record no longer counts as finished. No projects are inferred from legacy payments.

New overseas contracts quote daily taxable profit from host population. The rates are 1.5% below 10 million, 2% from 10 million and 2.5% from 50 million. Existing ventures retain their profit. Old client snapshots require a refresh to show new quotes.
