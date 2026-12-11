# Step-by-Step Guide: How to Use Republic Subsystems in Unreal Blueprints

This tutorial provides complete visual instructions on how to access **`RepublicGameInstanceSubsystem`** and **`RepublicWorldSubsystem`** in Unreal Engine Blueprints & UMG UI Widgets.

---

## Step 1: Create a UMG UI Widget Blueprint
1. Open your Unreal Engine project.
2. In the **Content Browser** (at the bottom of the editor window), right-click inside your `Content` folder.
3. Hover over **User Interface** and click **Widget Blueprint**.
4. If prompted to choose a parent class, select **User Widget**.
5. Name your new widget blueprint: **`WBP_RepublicHUD`**.

---

## Step 2: Lay Out Your HUD Text Counters (Designer View)
1. Double-click **`WBP_RepublicHUD`** to open the Widget Editor.
2. In the top-left **Palette** panel, drag a **Canvas Panel** onto your root screen.
3. Drag a **Text** block onto the canvas (top-left corner).
4. In the **Details** panel on the right:
   - Rename `Text_0` to **`Text_Treasury`**.
   - Check the box labeled **Is Variable** (top right of Details panel).
   - Change text to `$50,000,000`.
5. Drag a second **Text** block onto the canvas:
   - Rename to **`Text_Stability`**.
   - Check **Is Variable**.
   - Change text to `Stability: 85%`.

---

## Step 3: Open the Event Graph & Search for `Get RepublicGameInstanceSubsystem`
1. At the top right corner of the Widget Editor window, click the **Graph** button (switching from *Designer* mode to *Graph* mode).
2. In the Event Graph canvas, **right-click on any empty grid space**.
3. In the search box that pops up, type:
   ```text
   Get RepublicGameInstanceSubsystem
   ```
4. Click on **`Get RepublicGameInstanceSubsystem`** under the *Republic > Economy* section.
5. The **`RepublicGameInstanceSubsystem`** node is now placed on your graph!

---

## Step 4: Hook Up Economy Data & Dynamic Events

### Option A: Read Macroeconomic Metrics Directly
1. Drag out from the **Return Value** (blue pin) of `Get RepublicGameInstanceSubsystem`.
2. In the menu search bar, type:
   ```text
   Get Macro Economy State
   ```
3. Drag out from the return value of `Get Macro Economy State` and type:
   ```text
   Break FRepublicMacroEconomyState
   ```
4. You will now see all individual values: `TreasuryBalance`, `GDPGrowthRate`, `InflationRate`, `PublicTrustScore`, `NationalStabilityIndex`!

### Option B: Bind to Real-time Economic Change Events
1. Drag out from `Get RepublicGameInstanceSubsystem` return value pin.
2. Type:
   ```text
   Assign On Economy State Changed
   ```
3. Connect **`Event Construct`** pin to the **`Bind Event to OnEconomyStateChanged`** execution pin.
4. Drag off `New Economy State` pin -> `Break FRepublicMacroEconomyState` -> drag `Treasury Balance` into your `Text_Treasury` **Set Text (Text)** node.

---

## Step 5: Add the HUD to Your Player Screen & Test
1. At the top toolbar of Unreal Editor, click **Blueprints** -> **Open Level Blueprint**.
2. Drag off the **`Event BeginPlay`** execution pin.
3. Add the **`Create Widget`** node.
4. In the **Class** dropdown, select **`WBP_RepublicHUD`**.
5. Drag off the **Return Value** pin of `Create Widget` and add **`Add to Viewport`**.
6. Click **Compile** and **Save**.
7. Hit **Play (PIE)** in Unreal Editor! Your Republic HUD live metrics will now display on your 3D game screen!
