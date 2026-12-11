# RepublicCoreUE - Native Unreal Engine C++ Plugin

`RepublicCoreUE` is the official C++ Plugin module enabling **Republic Game** simulation, macroeconomic models, political factions, workspace suite tools, and parliamentary voting directly inside **Unreal Engine 5** and **Unreal Engine 4**.

---

## Plugin Features

1. **`URepublicGameInstanceSubsystem`**:
   - Manages simulation lifecycle across map/level transitions.
   - Handles save/load persistence (`SaveGameState`, `LoadGameState`).
   - Maintains macroeconomic metrics (GDP, Inflation, Treasury Balance, Public Trust, National Stability).
   - Fires dynamic events (`OnEconomyStateChanged`, `OnCrisisTriggered`, `OnTurnAdvanced`) callable in **UMG UI Widgets** and **Blueprints**.

2. **`URepublicWorldSubsystem`**:
   - Manages per-level simulation ticks (`AdvanceTurnTick()`).
   - Processes parliamentary bill voting (`PassLegislativeBill()`).
   - Triggers emergency world events (`TriggerCrisis()`).

3. **`URepublicWorkspaceComponent`**:
   - Attach to 3D Actors in Unreal levels to turn them into interactive Presidential Office tools (Executive Desk, Red Hotline Telephone, Intelligence Terminal, Visitor Chair).

4. **`URepublicLegislatureComponent`**:
   - Attach to 3D Seats in Parliament Chamber to drive voting animations and party seat allocations.

5. **`RepublicTypes.h`**:
   - Full Blueprint exposure (`USTRUCT`, `UENUM`) for `FRepublicMacroEconomyState`, `FRepublicFactionData`, `FRepublicCalendarDate`, and `ERepublicScenarioPreset`.

---

## Installation & Setup

1. Copy the `RepublicCoreUE` folder into your Unreal Engine project's `Plugins/` directory:
   ```
   YourUnrealProject/
   └── Plugins/
       └── RepublicCoreUE/
           ├── RepublicCoreUE.uplugin
           └── Source/ ...
   ```
2. Open your Unreal Engine project.
3. Unreal Editor will detect the plugin and prompt you to compile it. Click **Yes**.
4. In Unreal Editor, go to `Edit -> Plugins` and verify that **Republic Core UE Framework** is enabled.

---

## Blueprint Usage Example

- **Get Subsystem**: In any Blueprint, right click and search for **`Get RepublicGameInstanceSubsystem`**.
- **Listen to Economic Updates**: Drag out from the subsystem node and select **`Assign On Economy State Changed`** to bind your UMG HUD counters.
- **Pass a Bill**: Call `PassLegislativeBill("Infrastructure Investment Act", 5000000.0, 5.0)` from your Parliament UI!
