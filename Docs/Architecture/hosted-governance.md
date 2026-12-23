# Hosted governance and international play

The signed-in office receives server-generated actions with each briefing. Each action is checked against the latest role, term, receipt count, target and applicable offer. Existing request IDs return their saved receipt only for the same action. The service stages the affected country records under the shared save lock. A failed save restores the prior records, treasury references and diplomatic status.

| Area | Rules |
| --- | --- |
| Assembly | Use constituency grants and a single eligible committee chair to reach 51 seats. A majority opens the existing seven policy categories, each once per term. Bills use the country vote and national accounts. |
| Industry | Produce 100 industrial supplies for R2m once per term. List 100 units for R5m, withdraw, or use them for readiness. The first eligible purchase settles cash and goods together. |
| Diplomacy | Recognition contributes to national strength. Sanctions by either side block trade. They do not erase the historical recognition of sovereignty. Both players must offer an alliance for it to take effect. |
| Defense | Equipment uses 100 supplies for ten readiness points. A joint exercise costs the initiator R3m once per term and adds five points to both allies. A hosted border deployment adds five points. Readiness caps at 100. |
| Intelligence | A private assessment costs R1m, waived for allies. It reports a readiness range at a specific tick. Other countries do not receive the report. |
| Standings | Public comparison uses composite national strength, country names and bilateral diplomatic positions. Treasury balances, internal approval and private decisions stay out of standings. |

The market supports instant purchases and private installment bids on a 100-unit listing. Buyers offer R3m or R4m total. Sellers can counter once at R1m above the bid. The first completed purchase or accepted agreement closes competing offers. Acceptance delivers 25 units immediately. Three further shipments of 25 follow at fifteen-minute intervals measured from the last successful delivery. Each shipment transfers one quarter of the agreed price. A missed interval never triggers a burst of catch-up charges. Sanctions, missing goods and inadequate funds suspend settlement. Either government can cancel unfulfilled installments. Accepted agreements continue across changes of government. The seller cannot list or equip the reserved stock.
 The server still runs the local and hosted modes as separate worlds. Player correspondence is unchanged.

Verification uses HostedGovernanceTests, the extended Tools/test-office.mjs five-player HTTP restart test, and the Godot display suite. These checks do not establish production capacity. Each office action serializes the participating countries and writes a world save, so larger lobbies need throughput testing.

## Frontier and intelligence

A government can initiate one challenge per elected term against a sanctioned country. Both must be out of existing contests and ceasefires. The challenger needs at least 60 readiness, spends R6m and loses two approval points. The ten-minute warning runs on the host clock including offline time. The defender can request mediation or pay R2m to reinforce. Withdrawal avoids battle. Accepting mediation restores one approval point. Trade pauses for the duration.

Battle compares national combat strength at the deadline. The defender gets a 5% advantage or 20% after reinforcement. A valid private survey of the rival adds 10% effectiveness. The defender wins ties. The winner loses six readiness points and gains two approval points. The loser loses twelve readiness and four approval points. A one-hour ceasefire protects both sides after combat or withdrawal.

A survey costs R2m and produces a rounded force estimate valid for 30 minutes. A R1m counterintelligence screen blocks new surveys for 30 minutes. A detected mission costs its sponsor one additional approval point. The target receives a detection notice. A survey attempt occupies the intelligence team for 30 minutes even on failure. No country receives another player's private report.

## Multiplayer audit, 23 December 2026

The local five-player run with seed 20261222 exercised restart, competing buyers, contract cancellation, detection, mediation and domestic decisions. The five policy paths ended at R122m / 59 approval, R147m / 54, R157m / 49, R187m / 39 and R145m / 38. The highest-cash path sacrificed 20 approval points against the highest-approval path. These are opening choices, with no evidence yet of long-run win rates.

The host now offers seven additional cabinet seats, six enterprise proposals, national works and district meetings. Two personal meetings share a daily allowance. Finance can take a delegated meeting. District trust affects incumbent support. Construction advances on active heartbeats and rolls back on save failure. Frontier warnings run while offline, which leaves absent defenders reliant on automatic defense. Test longer absences and larger lobbies before tuning that window.

Local monetary controls, overseas private ventures and the full range of domestic commands still need parity checks.
