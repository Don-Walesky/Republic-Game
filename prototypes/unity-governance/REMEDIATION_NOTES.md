# Project Overview

- **Game Title:** Republic
- **High-Level Concept:** A political governance simulation where the player campaigns for office (courting influencers and lobbyists), wins an election, then governs a nation for a 48-month term — balancing four pillars (Approval, Economy, Stability, Diplomacy) and deep macro metrics (GDP, HDI, inflation, employment, treasury, loans) against crises, legislative politics, and cabinet management.
- **Players:** Single player.
- **Inspiration / Reference Games:** Democracy series, Suzerain, Tropico (governance/stat-management).
- **Tone / Art Direction:** Serious political dashboard UI; dark theme with gold/blue/green accents (UI Toolkit `RepublicStyles.uss`).
- **Target Platform:** PC / WebGL (dashboard-style, mouse-driven).
- **Screen Orientation / Resolution:** Landscape.
- **Render Pipeline:** Inherited from the 2D Platformer template (URP/Built-in — not central to this UI-driven module).

> Note: The project sits on top of Unity's 2D Platformer microgame template (`Assets/Scripts/Mechanics`, `Assets/Tutorials`, `Assets/Tiles`). The actual game is the **Republic** module (`Assets/Scripts/Republic/`, `Assets/UI/Republic/`, scene `Assets/Scenes/RepublicScene.unity`).

# Game Mechanics

## Core Gameplay Loop
Phase FSM in `RepublicGameManager`: `MainMenu (Nation Select) → Campaign (Influencer/Lobbyist meetings) → ElectionSync (mock cloud + vote count) → Governance (48 monthly turns) → GameOver`. During Governance the player passes bills, manages cabinet, sets budget/tax, draws loans, and resolves crisis events; each End-Turn ticks the economic simulation in `StatsManager.TickMonthlyStats()`.

## Controls and Input Methods
Mouse-driven UI Toolkit dashboard. No gameplay input backend involved — all interaction is via UXML buttons/sliders bound in `RepublicViewController`.

# UI
UI Toolkit (UXML/USS), one `UIDocument` whose `visualTreeAsset` is swapped per phase by `RepublicViewController`:
- `NationSelection.uxml` — three nation buttons.
- `CampaignOffice.uxml` — bloc-support bars, active-meeting card, four action buttons (`btn-meeting-accept/counter/secret/decline`), `btn-launch-election`, sync overlay.
- `GovernanceDashboard.uxml` — pillar meters, tabbed panels (dashboard/legislature/cabinet/budget/metrics), crisis + game-over modal overlays.

# Key Asset & Context

Files central to this remediation:
- `Assets/Scripts/Republic/UI/RepublicViewController.cs` — view binding; contains the meeting-button bug.
- `Assets/Scripts/Republic/Core/CampaignManager.cs` — has unused `HandleLobbyistAccept()` / `HandleLobbyistDecline()`.
- `Assets/Scripts/Republic/Core/StatsManager.cs` — `InitializeFromNation()` overrides nation stats.
- `Assets/Scripts/Republic/Core/RepublicGameManager.cs` — save capture; `CaptureSaveState()`.
- `Assets/Scripts/Republic/Model/SaveState.cs` — `ToJson()` / `FromJson()` (load path unused).
- `Assets/Scripts/Republic/Core/LegislativeManager.cs`, `LobbyManager.cs`, `CabinetManager.cs` — minor typo fixes.
- `Assets/Scenes/RepublicScene.unity` — verify wiring only (read-only).

# Findings Being Addressed (priority order)

1. **[BLOCKING] Lobbyist meetings are dead-ends.** In `BindCampaignOffice()`, `btn-meeting-accept` and `btn-meeting-decline` call only `HandleInfluencerAccept()` / `HandleInfluencerDecline()`, both of which early-return when `activeInfluencer == null`. During a lobbyist meeting nothing happens and the campaign queue stalls. `HandleLobbyistAccept()` / `HandleLobbyistDecline()` are never called.
2. **[CONTENT] Nation stats overridden.** `StatsManager.InitializeFromNation()` clamps most pillars to ~28 regardless of authored `NationSO` values, flattening the three nations' differences in Governance.
3. **[FEATURE GAP] Save is mocked, no load.** `CaptureSaveState().ToJson()` is only `Debug.Log`'d; `SaveState.FromJson()` is never called — there is no persistence or reload.
4. **[POLISH] Player-facing typos:** "Ggains", "Restulated", "Portoflio", "procurement procurement", plus confirm loyalty-cap interactions in `ResolveDefectionLetGo/Patronage`.

# Implementation Steps

### Step 1 — Fix lobbyist meeting dead-end (BLOCKING)
- **Description:** In `RepublicViewController.BindCampaignOffice()`, change the `btn-meeting-accept` and `btn-meeting-decline` handlers to branch on the active meeting type: if `CampaignManager.Instance.activeLobbyist != null` call `HandleLobbyistAccept()` / `HandleLobbyistDecline()`, else call the influencer handlers. (Counter/Secret remain influencer-only, already hidden for lobbyists in `RefreshCampaignUI`.)
- **Assigned role:** developer
- **Dependencies:** None
- **Parallelizable:** Yes

### Step 2 — Verify campaign flow end-to-end
- **Description:** Enter Play mode on `RepublicScene`, run a full campaign that includes at least one lobbyist meeting, confirm the queue advances through both influencers and lobbyists to the "Queue Completed" state, then trigger election night and reach Governance. Confirm no console errors.
- **Assigned role:** developer
- **Dependencies:** Depends on Step 1
- **Parallelizable:** No

### Step 3 — Nation differentiation (CONTENT — pending user decision, see Open Questions)
- **Description:** Adjust `StatsManager.InitializeFromNation()` so authored `NationSO` values meaningfully drive starting Governance stats instead of being flattened to ~28. Preferred approach (pending confirmation): scale each starting pillar toward a low-difficulty baseline rather than hard `Mathf.Min`, preserving relative differences between nations.
- **Assigned role:** developer
- **Dependencies:** None (independent of Step 1)
- **Parallelizable:** Yes

### Step 4 — Real save/load (FEATURE — pending user decision on scope)
- **Description:** Add a persistence layer that writes `SaveState.ToJson()` to `Application.persistentDataPath` and a load path using `SaveState.FromJson()` that restores managers on launch/continue. Minimum viable: local-file save + a "Continue" entry point. Requires new restore methods on managers (e.g. `StatsManager.RestoreFromSave(SaveState)`).
- **Assigned role:** developer
- **Dependencies:** Depends on Step 2 (stable flow first)
- **Parallelizable:** No

### Step 5 — Text polish & loyalty-cap review
- **Description:** Fix player-facing typos ("Ggains" → "Gains" in `RepublicViewController` mass-defection option 1; "Restulated" → "Resulted" and "Portoflio" → "Portfolio" in `CabinetManager`; "procurement procurement" in `RepublicGameManager` cabinet DB seed). Review whether `ResolveDefectionLetGo()` setting `loyalty = 45f` (below the 68 cap) and `ResolveDefectionPatronage()` +35 clamp are intended.
- **Assigned role:** developer
- **Dependencies:** None
- **Parallelizable:** Yes

# Verification & Testing
- **Step 1/2 (critical path):** Manual Play-mode test — campaign with a lobbyist meeting must not stall; Accept adds the sponsorship (`lobbyistContractsSigned`, +funding, capitalist support up / labor down), Decline drops capitalist support; queue reaches completion; election → Governance transition works.
- **Step 3:** Start each of the three nations; confirm starting pillars/metrics visibly differ and match relative `NationSO` intent while remaining a challenging climb.
- **Step 4:** Save mid-Governance, restart Play mode, load, and confirm turn/stats/seats/ministers/pending events restore correctly via round-trip `ToJson`/`FromJson`.
- **Step 5:** Visual scan of the affected UI strings in Play mode; console clean of errors/warnings.
- **Scene wiring (all steps):** Confirm `RepublicViewController`'s `uiDocument` and the three `VisualTreeAsset` fields are assigned in `RepublicScene.unity`, and that a `RepublicGameManager` object exists.

# Open Questions (please confirm before implementation)
1. **Scope:** Fix only the blocking lobbyist bug (Steps 1–2, +5 polish), or the full remediation (Steps 1–5 including nation tuning and real save/load)?
2. **Nation stats (Step 3):** Keep the "all nations start low for a hard climb" design but *preserve relative differences*, or let authored `NationSO` values drive starting stats directly (more variety, easier starts for strong nations)?
3. **Save/load (Step 4):** Local-file persistence only, or is real cloud sync (currently mocked) in scope for a later pass?
