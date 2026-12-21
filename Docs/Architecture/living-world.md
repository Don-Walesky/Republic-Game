# Living World audit and delivery plan | 21 December 2026

## Baseline and evidence

Fetched origin. Main a5589cb is an ancestor of Living Presidency 00092b4 (13 additional commits, 141 changed files, +21658/-11564). Retain its journal, campaign, office routing, national accounts and receipt fixes. Remaining divergent remote heads cover archived engine prototypes, documentation hierarchy and Copilot agent guidance. Build-fix heads are already ancestors. Isolate work on feature/republic-living-world. No main merge.

Read alongside [the earlier inventory and bridge review](web-audit.md). This pass traces the high-risk paths below and runs the solution tests. Other classifications are provisional pending end-to-end verification. The baseline passed 1000 Release tests, zero skipped, SDK 10.0.302 targeting net8.0. Core, App (DI 10.0.10), CLI and xUnit 2.9.3 tests use nullable checks and warnings as errors. Restore needs NuGet audit access. Actions uses SDK 8 on Ubuntu. Main run 42257236429 failed with no reported steps or logs on job 128027559965. Workflow comments attribute this to billing. Confirm in owner settings before claiming a cause. Feature pushes are outside the configured push filter. Verify on PR.

## Baseline inventory and confirmed bug register

|Area|Classification|Evidence and impact|
|---|---|---|
|A1 National strength and rankings|Implemented but defective|NationalStrength averages six components including two constants of zero. Ceiling at most 66.67%. R1B caps the treasury-only economic term.|
|A2 Narrative decisions|Implemented but defective|NarrativeEngine defines tick triggers. No production caller of EvaluateNarrativeTriggersAsync was found. Choice lookup falls back twice, accepts dormant stories and resolves before effects. EconomicService ignores negative deposits so border deployment is free. Approval has no handler. No StoryChoiceMadeEvent subscriber found in src.|
|A3 Crisis lifecycle|Implemented but defective|RepublicEngine evaluates each tick. CrisisTriggerEngine guards only equal ticks. Sustained thresholds can republish events. Fiscal option declares +R100M without a linked source. Verify settlement before asserting money changed.|
|A4 Rival AI|Requires redesign|RivalAIService selects player-country or first country, uses global R25M deposit and lacks an explicit infiltrator on the infiltration call.|
|Elections|Requires further verification|ElectionService can derive 90 incumbent plus 10 opposition at the upper bound. At the lower bound 10 plus 80 leaves 10 undecided. Check all campaign updates for conservation.|
|Yield, capacity, tax, debt, public works|Partially implemented|NationalYieldSchedule defines four six-hour WAT boundaries and eight per evaluation. Cycle, offline, cabinet and capacity tests exist. Prove long absences drain backlog exactly once and reconcile against country ledger.|
|Office, onboarding, ministers, correspondence|Partially implemented|ExecutiveOffice reads local state. Existing campaign, journal and appointment flows need browser and timing trials.|
|Persistent character memory, delegation, demographic polling|Requires further verification|Trace official identity across reshuffles, polling cohorts and delegated authority before adding models.|
|Story integration|Implemented but not integrated|App registers singleton. SaveGameManager captures flags. Choice calls found only in tests. No country or chosen option in snapshot.|
|Strategies, province overlays, global news, trade, legacy|Partially implemented|Reuse country profiles, domestic news, host international commands, Country.History and AchievementService. Verify each layer, public redaction and settlement separately.|
|Opposition and succession|Requires further verification|Term history and party changes exist. Test loss of executive access across every command and reconnect.|
|Browser multiplayer and ARM64 operations|Requires redesign|RepublicHost uses TcpListener. Godot local JSON and file dispatch cannot establish server ownership. No dedicated ASP.NET project in solution.|
|Analytics and load testing|Requires further verification|Trace TelemetryService output separately from consented session metrics. No capacity inferred from unit tests.|
|Council|Not implemented in reviewed paths|Defer until bilateral reliability is demonstrated.|

## Debt, risks and architecture decision LW-01

Keep the C# simulation and 2D Godot Compatibility client. Extract one handler per command behind the existing router. Separate country state, player identity and expiring office authority. Server derives country from authenticated membership and validates office at execution. Serialize world mutations initially. Commit command receipt, ledger postings, state version and event outbox together. Scope request keys to actor and command with payload comparison. Persist RNG seed and simulation position for replay. CountryProfileFactory already accepts seeded randomness. Use RepublicTime for gameplay deadlines and UTC for audit timestamps.

Highest risks are global EconomicService versus Country.Treasury divergence, mutable indicators, concurrent saves, replayed commands and stale permissions. Keep singleton story effects away from multiplayer until country isolation tests pass. Restore archived saves into a copy, check balances and history, and retain original for rollback. Normalize inflation fractions versus happiness and approval points at typed boundaries. Replace culture-dependent C0 crisis output with R. Verify legacy currency strings across all views. Test election totals, offline scheduling and duplicate event delivery before balance changes.

Split PresidentialDeskBridge exports and commands, snapshot projections by domain, Country rules by aggregate and Program composition by transport. Extract ExecutiveOffice and PresidentialDesk views around shared navigation and Onboarding steps around persisted progress. Preserve wire names with snapshot fixtures.

## Dependencies, integration and acceptance

1. P0 reproducible build → A2 validation and debit → scoped ledger and authorization → country-specific approval and delayed story queue. Reject stale, unknown, duplicate and unfunded commands without side effects. Reload must preserve outcomes.
2. P0 ledger → A3 persisted country/cause episodes → A4 budgeted target selection → A1 projections. Exercise emerging, developing, critical, intervention, recovery and resolved states across reload. Notify on transitions only. Balance relief against debt or reserves. Test AI-to-AI actions and conserved funds. Compare productivity per worker, fiscal sustainability, education, health, infrastructure, institutions, treaty compliance, influence, readiness, equipment and logistics across size and age cohorts. Show contributions and test hoarding resistance before publishing ranks.
3. P0 authority → ASP.NET HTTPS commands and WebSocket deltas with snapshot resync. Use revocable sessions, rate limits, admin separation and version checks. Export Godot HTML5/WASM without local processes. Publish linux-arm64 behind TLS reverse proxy on Ubuntu. Start with single writer and durable transactional storage. Use systemd restart, graceful drain, structured logs, disk and memory alerts, scheduled off-host backups and tested snapshot rollback. Measure cost against $20/month before provisioning.
4. P1 verified events → Chief of Staff inbox grouped by urgency, deadline and consequence → mandates, character memory, delegation and crisis chains. Show forecast ranges separately from actual ledger changes. Compare seeded multi-year strategy runs for scarcity, inflation, growth, approval, elections and recovery. Record anonymized onboarding funnel, first decision time, errors, latency and D1/D7 retention separately from simulation telemetry.
5. P1 2D journey → identity and flag, resources, adviser, mandate, election, briefing, first decision and objective within 15 minutes. Measure countdown before changing it. Restrict acceleration to isolated practice. Reuse executive typography, keyboard focus, scalable text and labelled status. Test narrow and wide browser layouts.
6. P2 event history → RGNN, archives, achievements and public profiles. Province projections → selectable political, economic, infrastructure, resources, demographic, security, electoral and project layers. Reconcile each with server data. Extend AI strategies and rankings after balance tests.
7. P3 office permissions → opposition and return to office. Transactional trade → international markets → Council only after ownership, bilateral diplomacy, communications and trade pass integration tests.

Load stages 5, 10, 25, 50, 100, 150 and 200 active clients must register, decide, trade, message and reconnect. Inject restart and duplicate requests. Stop on any leaked state, duplicate settlement, lost receipt or clock regression. Record p95 latency, CPU, memory, bandwidth and recovery time per stage. No production capacity claim until measured.

## Increment 1 | A2 engine rules and save compatibility

The engine accepts only an active story and one of its own stable option IDs. Nationalization credits R500M and opens the assembly debate. Auction credits R1.2B without that debate. Deployment requires R50M and leaves the decision open if unfunded. A resolved story rejects retries. New story snapshots add nullable SelectedChoiceId. Existing saves retain resolution flags with an unknown historical choice. No backfill or migration is required. Refresh outstanding options from the engine after upgrade because previously generated option GUIDs expire.

Scope remains single-world engine tests. WorldManager.Snapshot omits the EconomicService indicators, so a restored story flag alone cannot guarantee durable settlement. SaveGameManager captures CurrentTick but its load path needs a clock restoration test. Avoid wiring live decisions to this balance. Next route through authenticated country handlers with a durable receipt and explicit approval target. Verify rollback on save failure, concurrent commands against different stories, two-country isolation, Godot inbox refresh and reload in a fresh process. Do not equate faction approval with national happiness.

Run Tools/Verify-LivingWorld.ps1 from PowerShell with the .NET SDK and NuGet access. The script restores, builds all projects and runs Release tests with coverage. On Windows with scripts disabled, use a process-scoped RemoteSigned policy for this local script.

Verification on Windows with SDK 10.0.302 completed with zero build warnings or errors, 1003 passed, zero failed or skipped and Cobertura output. Browser, ARM64 and hosted CI remain unverified.

## Increment 2 | Sovereign story settlement

RepublicHost.GetPendingStories and SubmitStoryChoice use the existing host clock, registered country, owner and ElectoralCareer. Missing party identity, opposition status or a ruling party mismatch denies access. The story catalogue is shared with the legacy engine. The host projects the catalogue from the current tick and country receipts. The legacy global engine is a separate simulation path and must never settle a host command.

Country.StoryReceipts defaults to empty in older saves. Each receipt retains the request, story, option, tick, signed cash, realized approval points and follow-up. A matching retry returns its receipt. Reusing the key for a different choice fails. Each story resolves once per nation. Country.ApprovalRating currently aliases HappinessRating. Ledger cash has zero direct GDP impact. The host lock covers validation through temporary-file replacement. A failed write restores the previous treasury, approval, accounts and receipt list. No global flags are assigned to countries during migration.

Four focused host tests passed covering reload, follow-up, two-country isolation, failed persistence, stale office, insufficient funds, concurrent submission and replay. This is an in-process command. Caller authentication, browser transport, inbox presentation, long-run balancing of gas proceeds and delayed chains remain open. Do not expose a caller-supplied player ID to a browser.

## Increment 3 | Crisis episodes and simulation save slots

The tick engine now opens one episode per category and target. Insurgency is per country. Fiscal, public happiness, military and seismic signals still use the legacy world scope. Never infer a player country for those signals. An unresolved condition develops on the next evaluation and becomes critical after five ticks. Accepted responses enter intervention. Three safe ticks after entering recovery close the prompt and start a ten-tick cooldown. These provisional balancing values need playtesting. Alerts fire on entry. Global decisions retain their original simulation scope.

Invalid or unaffordable responses remain pending. Fiscal drawdown transfers R100M only from EmergencyReserve previously set aside from the economic balance. It starts empty. No automatic endowment or existing desk reserve is assumed. A player-facing reserve allocation control and a fully country-specific fiscal model remain open.

World snapshots now retain episodes, pending decisions, economic indicators, demographics and factions. New full saves also capture the time system and controlled WAT elapsed duration independently of tick count. Legacy slots without clock metadata leave the clock unchanged. Missing indicators use initial defaults and missing episode lists start empty. The shared host save remains separate. Release regression run passed 1011 tests including the existing independently advanced project clock, slot reload, response funding, recovery and two-country insurgency.

## Increment 4 | Rival actions in the simulation engine

At each 100-tick evaluation, a rival gets at most one turn. Select eligible foreign targets by oldest contact first, then low stability for aggressive rivals or reputation for other rivals, then country ID. A target rests for 300 ticks across all rivals. Friendly and allied countries are excluded from hostile activity. Neutral treaty proposals remain subject to the existing diplomacy service. The target interval is a playtest assumption. It does not replace treaty acceptance or expiry.

Economic rivals fund one standard road project at R500,000 and use the injected WAT clock to check delivery after 24 hours. Defensive rivals spend R15M from their own country only when foreign agents are present. Each opportunistic rival has three agents. Source and target networks, last turn and target ticks survive world save slots. The roster still comes from bot registrations. Registered targets of aggressive actions pay R100M for repairs if able, otherwise lose two stability points. The initiating rival spends R25M. Registered targets use automatic resolution, while legacy unregistered scenarios retain the original prompt. Costs, cooldowns and automatic repair need playtesting. No network command has been added.

Remaining work includes persistent bilateral treaty state, recipient-specific communications, coordinated transaction receipts across AI services and the host, and expanding domestic strategy beyond the first road. Intelligence assignments currently allow a registered bot without a sovereign treasury to use its limited starting agents. Economic and military spending requires a country.

Verification after increment 4 ran Tools/Verify-LivingWorld.ps1 on Windows. All four Release projects built with zero warnings or errors. All 1014 tests passed, none skipped, and Cobertura coverage was generated.

## Increment 5 | Closed browser office

See [the closed office runbook](../Operations/closed-office.md) for the scoring model, single-writer deployment, WAT epoch, invitation flow and test commands. Store login credentials only as salted ASP.NET Identity hashes in a private roster. The host exclusively selects the country. The browser sends only a story ID, option ID and retry key. Its view is rebuilt from the sovereign record. HTTP polling supports recovery from missed updates. WebSocket clock messages carry only the authoritative tick. Do not expose the separate TCP listener.

The private world provisions equivalent countries with civil unrest reachable through the first gas auction. World save version 1 adds optional NationalCrises on each country. Old saves default to an empty list. The online roster uses independent account IDs and cannot automatically adopt a local country. Stop the service before provisioning. Keep the roster and save together for disaster recovery. No migration of live accounts is included.
