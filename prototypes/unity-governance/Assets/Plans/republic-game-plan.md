# Project Overview
- **Game Title**: Republic
- **High-Level Concept**: A deep democratic governance simulator where players navigate a high-stakes Campaign Phase—courting influencers, striking gentlemen's agreements, and securing lobbying sponsorships—before embarking on a 4-year term of ruling a nation, balancing critical pillars, a bicameral legislature, cabinet appointments, budget management, and pressure events.
- **Players**: Single-player prototype designed with fully serializable state (JSON-ready) integrated with a mock cloud sync subsystem to simulate real-time API latency and synchronization for a cloud-based multiplayer architecture.
- **Inspiration / Reference Games**: *Democracy 4*, *Suzerain*, *Rogue State Revolution*, *Realpolitiks*.
- **Tone / Art Direction**: Serious, clean, professional, infographic-oriented dashboard (sleek modern political aesthetic using UI Toolkit).
- **Target Platform**: PC / Standalone Windows (using New Input System, mouse-driven).
- **Screen Orientation / Resolution**: Landscape (1920x1080).
- **Render Pipeline**: URP (Universal Render Pipeline).

---

# Game Mechanics

## Core Gameplay Loop
The gameplay loop is divided into two major cyclical phases:

### 1. Campaign Phase (Pre-Governance & Re-Election)
*   **The Campaign Office**: Overseen by a Campaign Manager, this is the central hub where the player tracks Campaign Polling, Funding, Endorsements, and Voting Blocs.
*   **Influencer & Lobbyist Meetings**: Political influencers (union bosses, tycoons, activists, faith leaders, etc.) and lobbyists (Defense Contractors, Pharma Alliance, Wall Street, PACs) approach the player.
*   **Meeting Actions**:
    *   *Accept Demand*: Make a public promise. Shapes starting governance stats but creates a mandatory obligation.
    *   *Counter-Offer*: Gamble on a compromise (percentage success chance).
    *   *Gentlemen's Agreement*: Backroom deal. Generates high campaign funding/endorsements with no public commitment, but introduces high scandal risk during governance.
    *   *Decline*: Reject the demand, losing potential support but keeping hands clean.
*   **Election Night**: Voting blocs and polling are evaluated. Funding is converted into a polling bonus.
    *   *Victory (50%+ Polling)*: Transition to the Governance Phase. Campaign promises modify starting stats, and secret agreements are scheduled as scandal triggers.
    *   *Defeat (<50% Polling)*: Game Over or restart the Campaign Phase.

### 2. Governance Phase (The Presidency)
*   **Term & Time Simulation**: A 4-year term (48 simulated months/turns). Each turn represents active time progression simulated via policy implementation, meeting activities, or budgeting.
*   **Pillars of Power**: The player must balance four core metrics (0-100%):
    1.  *Approval*: Public satisfaction with your rule.
    2.  *Economy*: Fiscal health, commercial productivity, and market stability.
    3.  *Stability*: Civil order, safety, and security.
    4.  *Diplomacy*: International standing, alliance strength, and trade relations.
*   **Country Metrics**: Deeper parameters including GDP, Human Development Index (HDI), Insecurity, Infrastructure, Employment, and Education.
*   **Treasury & Budget**: Adjust tax rates and budget spending on ministries. Take loans if treasury depletes. Avoid salary crises (unpaid public workers) when funds dry up.
*   **Bicameral Legislature (Senate + House)**:
    *   Proposed policies become bills that require passing both chambers.
    *   *Executive Orders*: Bypass legislature to force policy, but heavily penalize party legislator loyalty.
*   **Legislator Loyalty & Defection**:
    *   Your party's legislators in both chambers have loyalty scores that drift based on overall Approval and choices.
    *   *Mass Defection Crisis (Loyalty < 25%)*: Triggers a threshold crisis. Concede (patronage), let them go (lose seats), or purge.
    *   *Removal from Office*: If seats in either chamber drop to 0, you are instantly removed from office and must enter the campaign phase to regain office.
*   **Cabinet Management**: Appoint or sack ministers for various portfolios (Finance, Interior, Foreign Affairs, etc.). Each minister has loyalty and efficiency stats impacting country performance.

---

# UI Design

The UI will be built using **UI Toolkit (UITK)** for modern CSS flexbox layouts, scalable typography, and clean data-binding.

### 1. Nation Selection View
*   **National Profile Panel**: Displays a dropdown or selection cards for the 3 distinct starting nations:
    1.  *Republic of Oromia*: High starting GDP, high global diplomacy, but critical security crises (low stability) and massive unemployment.
    2.  *United States of Valoria*: Excellent starting stability and high education/HDI, but staggering national debt (low treasury) and stagnation (low economic growth).
    3.  *Sovereign Island of Kaelen*: Strong natural resource revenues (high budget/economy) and total stability, but low infrastructure, poor healthcare (low HDI), and tense international relations (low diplomacy).
*   **Country Briefing Card**: Dynamically shows the chosen country's profile, flag, starting metrics, and initial legislative seat layout.

### 2. Campaign Office View
*   **Header Panel**: Displays Polling (%), Campaign Budget ($), Endorsements, and Voting Bloc breakdown.
*   **Inbox/Meeting List**: ScrollView of approaching influencers/lobbyists waiting for a meeting.
*   **Interaction Dialogue Panel**: Displays the character portrait, demand description, and four interaction buttons:
    1.  `Accept Demand (Public Promise)`
    2.  `Counter-Offer [Chance: X%]`
    3.  `Gentlemen's Agreement (Private Deal)`
    4.  `Decline`
*   **Election Night Screen**: A dramatic full-screen overlay showing vote counts rolling in by bloc, converting funding to polling, and displaying the win/lose result. Includes a mock "Syncing Campaign Data to Cloud..." loading bar to simulate server synchronization.

### 3. Governance Dashboard View
*   **Top Bar (Four Pillars)**: Horizontal or radial progress meters displaying Approval, Economy, Stability, and Diplomacy with color-coded warning thresholds. Also displays the current Year, Month, and Treasury balance.
*   **Navigation Tabs**:
    *   *Dashboard*: General country overview, national feed, current scandals/agreements, mock cloud save status indicators, and "End Turn" button.
    *   *Legislature*: Displays the House (435 seats) and Senate (100 seats) breakdowns, legislator loyalty meters, proposed bills, and option to propose a bill or sign an Executive Order.
    *   *Cabinet*: Portfolios showing active ministers. Displays efficiency, loyalty, and options to sack/appoint.
    *   *Budget*: Sliders for Tax Rate and Public Spending, showing projected deficit/surplus and active loans.
    *   *Country Stats*: Panel showing GDP, HDI, Insecurity, Infrastructure, Employment, and Education metrics.
*   **Crisis & Pressure Event Dialog Overlay**: Centered modal overlay that interrupts play for event choices (lobbyist pressure, scandals, Mass Defection, Salary Crisis). Prevents gameplay progression until a decision is made.
*   **Cloud Status Header**: Small indicator at the top right showing "Synced" or "Syncing..." to reinforce the cloud gameplay feel.

---

# Key Asset & Context

All scripts, styles, and markup files will be contained in `Assets/Scripts/Republic` or `Assets/UI/Republic` to keep them clean and separate:

```
Assets/Scripts/Republic/
├── Core/
│   ├── RepublicGameManager.cs     // Main state machine & Mock Cloud Sync (Load/Save simulation)
│   ├── CampaignManager.cs        // Manages campaign polling, funding, and influencer negotiations
│   ├── GovernanceManager.cs      // Tracks turns, simulated months, and core cycle
│   ├── StatsManager.cs           // Manages starting nations, the 4 pillars, GDP, HDI, and Treasury
│   ├── LegislativeManager.cs     // Manages Senate/House seats, loyalty, and defection crises
│   ├── CabinetManager.cs         // Handles ministers, portfolios, and efficiency
│   └── LobbyManager.cs           // Manages lobbyists, obligations, and scandal events
├── Model/
│   ├── NationSO.cs               // ScriptableObject for Starting Nations configuration
│   ├── InfluencerSO.cs           // ScriptableObject for Influencers
│   ├── LobbyistSO.cs             // ScriptableObject for Lobbyists
│   ├── PolicyBillSO.cs           // ScriptableObject for Policies / Bills
│   ├── CrisisEventSO.cs          // ScriptableObject for Crisis / Pressure events
│   └── SaveState.cs              // JSON-serializable class representing full game state
└── UI/
    ├── RepublicMainMenuController.cs  // UITK controller for Nation Selection screen
    ├── CampaignViewController.cs      // UITK controller for Campaign Office & Meetings
    ├── GovernanceViewController.cs    // UITK controller for Main Governance Dashboard
    ├── CabinetViewController.cs       // UITK sub-controller for Cabinet screen
    ├── LegislatureViewController.cs   // UITK sub-controller for House/Senate & Bills
    ├── BudgetViewController.cs         // UITK sub-controller for Treasury & Tax sliders
    └── CrisisOverlayController.cs      // UITK sub-controller for event dialogue popup

Assets/UI/Republic/
├── Documents/
│   ├── NationSelection.uxml       // Nation Selection screen layout
│   ├── CampaignOffice.uxml        // Campaign Phase layout
│   └── GovernanceDashboard.uxml   // Main Governance UI layout
└── Styles/
    └── RepublicStyles.uss         // Sleek, modern flat UI design system (colors, borders, padding)
```

---

# Implementation Steps

```
Step 1: Data Models & ScriptableObjects
├── Description: Create SO scripts (NationSO, InfluencerSO, LobbyistSO, PolicyBillSO, CrisisEventSO) to store static country configurations, influencer requests, lobbyist contracts, bills, and crises.
├── Assigned role: developer
├── Dependencies: None
└── Parallelizable: Yes

Step 2: Core Country Stats & Budget Engine (StatsManager)
├── Description: Implement country metrics (GDP, HDI, Treasury) tied to the selected NationSO profile. Build monthly tick calculations, deficit/surplus, tax/spending formulas, loan limits, and salary crisis triggers.
├── Assigned role: developer
├── Dependencies: Step 1
└── Parallelizable: No

Step 3: Legislative & Defection Mechanics (LegislativeManager)
├── Description: Implement Senate/House seat systems, party loyalty drifting with Approval, and the Mass Defection crisis threshold logic (<25% loyalty) and its outcomes (concede, let go, or purge).
├── Assigned role: developer
├── Dependencies: Step 2
└── Parallelizable: No

Step 4: Campaign Simulation Engine (CampaignManager)
├── Description: Implement campaign calculations, influencer/lobbyist negotiation choice effects, voting blocs, and Election Night logic.
├── Assigned role: developer
├── Dependencies: Step 1
└── Parallelizable: Yes

Step 5: Cabinet & Lobbyist Obligation systems
├── Description: Create CabinetManager (minister portfolio assignment, loyalty/efficiency modifiers) and LobbyManager (secret deals, obligations, and scandal triggers).
├── Assigned role: developer
├── Dependencies: Step 2, Step 4
└── Parallelizable: Yes

Step 6: Game State Serialization & Coordinator with Mock Cloud Sync (RepublicGameManager)
├── Description: Build a robust JSON-serializable game state class (SaveState) and coordinating state machine that simulates cloud API saves (using async tasks and mock latency logs) to transition between screens (Nation Selection -> Campaign -> Election Sync -> Governance -> Re-election).
├── Assigned role: developer
├── Dependencies: Step 3, Step 5
└── Parallelizable: No

Step 7: UI Toolkit Document Setup (UXML & USS)
├── Description: Author `.uxml` templates for NationSelection, CampaignOffice, and GovernanceDashboard, styled with a polished, modern political dashboard aesthetic in `RepublicStyles.uss`.
├── Assigned role: developer
├── Dependencies: None
└── Parallelizable: Yes

Step 8: UITK View Controller Binding & Integration
├── Description: Create UI Toolkit controllers (RepublicMainMenuController, CampaignViewController, GovernanceViewController, etc.). Bind buttons, sliders, list bindings, progress bars, and modal overlays to the core manager events.
├── Assigned role: developer
├── Dependencies: Step 6, Step 7
└── Parallelizable: No

Step 9: Testing, Verification & Playtesting Hooks
├── Description: Set up a diagnostic test UI overlay panel in UITK to instantly trigger Mass Defection, Scandal, Salary Crisis, and force election victory/defeat to verify all game flows.
├── Assigned role: developer
├── Dependencies: Step 8
└── Parallelizable: No
```

---

# Verification & Testing

### 1. Manual Cheat Console / Test Panel
Include a diagnostic test panel in the scene (visible only in Editor or developer builds) containing buttons to:
*   `Force Mass Defection`: Instantly sets party loyalty to 24% to test the defection crisis overlay.
*   `Force Salary Crisis`: Empties treasury to test public sector strikes/salary crises.
*   `Trigger Random Scandal`: Triggers a scandal event based on backroom campaign deals.
*   `Win Campaign / Skip to Governance`: Instantly passes campaign with 100% polling to test starting stat adjustments.
*   `Lose Campaign`: Instantly triggers a defeat to test return-to-campaign loop.
*   `Wipe All Seats`: Empties Senate seats to test instantaneous removal from office and campaign redirection.

### 2. Integration Verifications
1.  **Campaign Promise Carry-Over**: Verify that choosing "Accept Demand" on a Policy demand (e.g., healthcare spending increase) correctly modifies the starting stats when Governance starts.
2.  **Lobbyist Secret Deals**: Verify that signing a deal with a lobbyist during Campaign (e.g., Pharma Alliance) records the deal in `LobbyManager` and triggers the associated pressure event during Governance.
3.  **Bill Voting vs. Executive Orders**: Verify that passing a bill checks passing probability (House & Senate votes), whereas selecting "Executive Order" bypasses the vote but decreases legislator loyalty by a flat 20%.
4.  **Treasury and Loans**: Verify that when Treasury drops below $0, a loan is auto-drawn. If loan limit is exceeded, verify that a "Salary Crisis" event triggers immediately.
5.  **Multiplayer-Ready Serialization**: Verify that calling `SaveState.ToJson()` serializes the active game state (including active bills, cabinet members, country stats, and lobbyists' obligations) into a single valid JSON string, and can be successfully restored using `SaveState.FromJson()`.
