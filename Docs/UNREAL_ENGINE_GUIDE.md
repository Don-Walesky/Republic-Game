# Unreal Engine Integration Guide - Republic Game

This guide explains how to render and view the **Republic Game** 3D world, architectural systems, government districts, workspace suite, and live indicators inside **Unreal Engine** using the Python Script Renderer.

---

## Prerequisites

1. **Unreal Engine**: UE 4.27, UE 5.0, UE 5.1, UE 5.2, UE 5.3, UE 5.4, or UE 5.5.
2. **Python Editor Script Plugin**: Built into Unreal Engine (needs to be enabled).

---

## Step-by-Step Execution Instructions

### Step 1: Enable Python Editor Script Plugin in Unreal Engine
1. Launch **Unreal Engine** and open your project (or create a blank project).
2. Go to the top menu bar: `Edit` -> `Plugins`.
3. In the search box, type **`Python Editor Script Plugin`**.
4. Check the box to **Enable** it.
5. If prompted, click **Restart Now** to restart Unreal Editor.

---

### Step 2: Run the Python Builder Script

#### Method A: Via Top Menu (`Tools -> Execute Python Script`)
1. Open Unreal Editor.
2. Go to top menu: `Tools` -> `Execute Python Script...`.
3. Navigate to your project directory and select [`unreal_republic_builder.py`](../Tools/unreal_republic_builder.py).
4. Click **Open**.

#### Method B: Via Output Log Console
1. In Unreal Editor, open the Output Log (`Window` -> `Output Log`).
2. At the bottom left of the Output Log window, click the dropdown that says `Cmd` and change it to **`Python`**.
3. Paste the path or copy-paste the contents of [`unreal_republic_builder.py`](../Tools/unreal_republic_builder.py) and hit **Enter**.

---

The builder edits the active level and attempts to remove previously generated actors. Open a blank level or a separate copy before running it.

## What Will Be Generated in Your Unreal Level?

The script automatically spawns a complete **Grand Capitol Plaza Level** containing:

1. **Environment & Atmosphere**:
   - Directional Sun Light (Warm 5.0 Lux daylight)
   - Sky Atmosphere & SkyLight
   - Volumetric Fog & Unbound Post Process Volume
   - Grand Marble Capitol Floor & Courtyard

2. **Executive Presidential Office**:
   - Executive Desk, Terminal Screen, Red Hot-line Phone, Visitor Chairs
   - 3D Holographic Displays for Daily Calendar, Intelligence Feed & News Ticker

3. **National Legislative Assembly (Parliament)**:
   - Speaker Rostrum Podium
   - 300 Semicircular Voting Seats categorized by political parties (Populists, Conservatives, Socialists, Greens)
   - Overhead Legislative Dome Label

4. **Ministry District Quadrant**:
   - Ministry of Finance & Budget (Gold trim)
   - Ministry of Defense & Military (Crimson security trim)
   - Ministry of Foreign Affairs & Diplomacy (Azure blue trim)
   - Ministry of Interior & Intelligence (Royal purple trim)

5. **Economic & Resource Hub**:
   - Gold Reserve Tower ($50,000,000 Treasury)
   - Industrial Energy Grid (12.4 GW)
   - Agricultural Granary Hub (850,000 Tons)
   - Technology & Trade Hub (+$14.2M/mo)
   - Macroeconomic Indicator Dashboard Billboard (GDP +3.2%, Inflation 2.1%, Approval 68%, Stability 85%)

6. **Political Faction Pedestals & Media Stage**:
   - Faction Support Pillars (Populists, Reformists, Nationalists, Capitalists, Environmentalists)
   - National Press Briefing Stage with Podium & Camera Rigs

7. **Scenario Command Center**:
   - Preset Pillars for *Fledgling Democracy*, *Economic Crisis*, and *Post-War Reconstruction*

8. **Preset Cameras**:
   - `Republic_Cam_Overview`: Overhead view of the entire Plaza
   - `Republic_Cam_PresidentOffice`: View of Executive Office Desk
   - `Republic_Cam_ParliamentChamber`: View inside Legislative Assembly
   - `Republic_Cam_MinistryDistrict`: View of Ministry Quad & Economic Hub
