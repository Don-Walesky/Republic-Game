"""
===============================================================================
REPUBLIC GAME - UNREAL ENGINE WORLD & ARCHITECTURE BUILDER
===============================================================================
This Python script generates a full 3D visual level inside Unreal Engine (UE5/UE4)
representing all core architecture, simulation systems, departments, factions,
workspace tools, resource nodes, and interactive elements of the Republic Game.

HOW TO RUN IN UNREAL ENGINE:
-------------------------------------------------------------------------------
1. Open your Unreal Engine project (UE 4.27 or UE 5.0+).
2. Ensure the "Python Editor Script Plugin" is enabled:
   (Edit -> Plugins -> Search for "Python Editor Script Plugin" -> Check Enabled -> Restart Editor if prompted)
3. In Unreal Editor:
   - Go to top menu: Tools -> Execute Python Script...
   - Select this file: unreal_republic_builder.py
   OR
   - Open Output Log (Window -> Output Log)
   - Switch language dropdown at bottom-left of Output Log to "Python"
   - Paste the content of this file and hit Enter.
-------------------------------------------------------------------------------
"""

import sys
import math

try:
    import unreal
except ImportError:
    print("[ERROR] 'unreal' module not found. Please run this script inside Unreal Engine Editor with Python plugin enabled.")

def get_editor_actor_subsystem():
    """Retrieves the Editor Actor Subsystem (UE5) or fallback to EditorLevelLibrary (UE4)."""
    if hasattr(unreal, 'EditorActorSubsystem'):
        return unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    return None

def clear_existing_republic_actors():
    """Removes previous Republic generated actors to allow clean re-generation."""
    unreal.log("Cleaning up existing Republic Game actors in active level...")
    eas = get_editor_actor_subsystem()

    if eas:
        actors = eas.get_all_level_actors()
    else:
        actors = unreal.EditorLevelLibrary.get_all_level_actors()

    for actor in actors:
        if actor.get_name().startswith("Republic_"):
            if eas:
                eas.destroy_actor(actor)
            else:
                unreal.EditorLevelLibrary.destroy_actor(actor)

def spawn_actor(actor_class, location, rotation=unreal.Rotator(0, 0, 0), label_name="Republic_Actor"):
    """Spawns an actor of specified class into the current editor level."""
    eas = get_editor_actor_subsystem()
    if eas:
        actor = eas.spawn_actor_from_class(actor_class, location, rotation)
    else:
        actor = unreal.EditorLevelLibrary.spawn_actor_from_class(actor_class, location, rotation)

    if actor:
        actor.set_actor_label(label_name)
    return actor

def load_basic_mesh(mesh_path):
    """Loads a static mesh asset by path (e.g. Engine basic shapes)."""
    return unreal.EditorAssetLibrary.load_asset(mesh_path)

def create_block(location, scale=unreal.Vector(1, 1, 1), rotation=unreal.Rotator(0, 0, 0), mesh_shape="Cube", label="Republic_Block"):
    """Creates a basic 3D primitive block (Cube, Cylinder, Sphere, Cone)."""
    actor = spawn_actor(unreal.StaticMeshActor, location, rotation, label)
    if not actor:
        return None

    mesh_component = actor.static_mesh_component
    mesh_map = {
        "Cube": "/Engine/BasicShapes/Cube.Cube",
        "Cylinder": "/Engine/BasicShapes/Cylinder.Cylinder",
        "Sphere": "/Engine/BasicShapes/Sphere.Sphere",
        "Cone": "/Engine/BasicShapes/Cone.Cone",
        "Plane": "/Engine/BasicShapes/Plane.Plane"
    }

    mesh_path = mesh_map.get(mesh_shape, "/Engine/BasicShapes/Cube.Cube")
    mesh_asset = load_basic_mesh(mesh_path)

    if mesh_asset:
        mesh_component.set_static_mesh(mesh_asset)

    actor.set_actor_scale_3d(scale)
    return actor

def create_3d_text(location, text_content, scale=unreal.Vector(2, 2, 2), rotation=unreal.Rotator(0, 0, 0), color=unreal.Color(255, 255, 255, 255), label="Republic_Text"):
    """Creates a 3D Text render actor in the world."""
    actor = spawn_actor(unreal.TextRenderActor, location, rotation, label)
    if not actor:
        return None

    text_comp = actor.text_render_component
    text_comp.set_text(text_content)
    text_comp.set_world_size(48.0)
    text_comp.set_horizontal_alignment(unreal.HorizTextAligment.EHTA_CENTER)
    text_comp.set_text_render_color(color)
    actor.set_actor_scale_3d(scale)
    return actor

def setup_environment_and_lighting():
    """Sets up directional sun light, skylight, atmospheric fog, and grand plaza base."""
    unreal.log("Building Environment & Lighting...")

    # Sun Light
    sun = spawn_actor(unreal.DirectionalLight, unreal.Vector(0, 0, 1000), unreal.Rotator(-45, -30, 0), "Republic_SunLight")
    if sun:
        light_comp = sun.light_component
        light_comp.set_intensity(5.0)
        light_comp.set_light_color(unreal.LinearColor(1.0, 0.95, 0.88, 1.0))

    # Sky Atmosphere
    spawn_actor(unreal.SkyAtmosphere, unreal.Vector(0, 0, 0), label_name="Republic_SkyAtmosphere")

    # Sky Light
    skylight = spawn_actor(unreal.SkyLight, unreal.Vector(0, 0, 1200), label_name="Republic_SkyLight")
    if skylight:
        skylight.light_component.set_intensity(1.5)

    # Exponential Height Fog
    spawn_actor(unreal.ExponentialHeightFog, unreal.Vector(0, 0, 0), label_name="Republic_Fog")

    # Post Process Volume
    ppv = spawn_actor(unreal.PostProcessVolume, unreal.Vector(0, 0, 0), label_name="Republic_PostProcess")
    if ppv:
        ppv.unbound = True

    # Grand Plaza Base Floor
    create_block(unreal.Vector(0, 0, -20), scale=unreal.Vector(300, 300, 0.2), mesh_shape="Cube", label="Republic_Plaza_Floor")

    # Inner Marble Courtyard
    create_block(unreal.Vector(0, 0, -10), scale=unreal.Vector(180, 180, 0.1), mesh_shape="Cube", label="Republic_Courtyard_Marble")

    # Central Title Banner
    create_3d_text(unreal.Vector(0, 0, 1500), "THE REPUBLIC OF DON-WALESKY\nCAPITOL GOVERNANCE COMPLEX", scale=unreal.Vector(6, 6, 6), color=unreal.Color(255, 215, 0, 255), label="Republic_Title_3D")

def build_executive_workspace():
    """Builds the Executive Presidential Workspace Suite (Desk, Phone, Calendar, Visitor lounge, Terminal)."""
    unreal.log("Building Executive Presidential Workspace...")
    origin = unreal.Vector(-5000, 0, 0)

    # Room Base & Walls
    create_block(origin + unreal.Vector(0, 0, 0), scale=unreal.Vector(35, 25, 0.3), mesh_shape="Cube", label="Republic_Workspace_Floor")
    create_block(origin + unreal.Vector(-1750, 0, 400), scale=unreal.Vector(0.5, 25, 8), mesh_shape="Cube", label="Republic_Workspace_Wall_Back")

    # Executive Desk
    create_block(origin + unreal.Vector(0, 0, 100), scale=unreal.Vector(6, 3, 2), mesh_shape="Cube", label="Republic_Desk_Executive")
    create_block(origin + unreal.Vector(-400, 0, 120), scale=unreal.Vector(1.5, 1.5, 2.5), mesh_shape="Cylinder", label="Republic_President_Chair")

    # Desktop Terminals & Workspace Tools
    create_block(origin + unreal.Vector(50, -80, 220), scale=unreal.Vector(0.8, 1.2, 0.8), mesh_shape="Cube", label="Republic_Desk_Terminal_Screen")
    create_block(origin + unreal.Vector(50, 80, 220), scale=unreal.Vector(0.4, 0.4, 0.4), mesh_shape="Cylinder", label="Republic_Desk_Red_Phone")

    # Visitor Chairs
    create_block(origin + unreal.Vector(400, -200, 100), scale=unreal.Vector(1.5, 1.5, 1.8), mesh_shape="Cylinder", label="Republic_Visitor_Chair_1")
    create_block(origin + unreal.Vector(400, 200, 100), scale=unreal.Vector(1.5, 1.5, 1.8), mesh_shape="Cylinder", label="Republic_Visitor_Chair_2")

    # Workspace Holographic Canvases & Titles
    create_3d_text(origin + unreal.Vector(0, 0, 700), "PRESIDENTIAL EXECUTIVE OFFICE\n(WorkspaceManager & TaskQueue)", scale=unreal.Vector(3, 3, 3), color=unreal.Color(100, 200, 255, 255), label="Republic_Workspace_Title")
    create_3d_text(origin + unreal.Vector(-1700, -800, 400), "DAILY CALENDAR:\n- Cabinet Meeting (09:00)\n- Legislative Debate (14:00)\n- Press Conference (16:30)", scale=unreal.Vector(2, 2, 2), color=unreal.Color(255, 255, 200, 255), label="Republic_Calendar_Display")
    create_3d_text(origin + unreal.Vector(-1700, 800, 400), "INTELLIGENCE & NEWS FEED:\n- GDP Growth steady at +3.2%\n- Faction tension in Western Province\n- Foreign trade deal pending", scale=unreal.Vector(2, 2, 2), color=unreal.Color(200, 255, 200, 255), label="Republic_News_Display")

def build_legislative_assembly():
    """Builds the Legislative Assembly (Parliament Chamber & Voting Seats)."""
    unreal.log("Building Legislative Assembly / Parliament Chamber...")
    origin = unreal.Vector(5000, 0, 0)

    # Grand Chamber Platform
    create_block(origin + unreal.Vector(0, 0, 0), scale=unreal.Vector(45, 45, 0.4), mesh_shape="Cylinder", label="Republic_Parliament_Chamber_Floor")

    # Speaker Podium & Rostrum
    create_block(origin + unreal.Vector(-1200, 0, 150), scale=unreal.Vector(4, 8, 3), mesh_shape="Cube", label="Republic_Parliament_Podium")
    create_3d_text(origin + unreal.Vector(-1200, 0, 380), "SPEAKER ROSTRUM\n(LegislatureService & Bill Voting)", scale=unreal.Vector(2.5, 2.5, 2.5), color=unreal.Color(255, 215, 0, 255), label="Republic_Parliament_Rostrum_Title")

    # Parliamentary Semicircular Seats
    party_colors = [
        ("Populist Reform Party (35% Seats)", unreal.Color(255, 80, 80, 255)),
        ("National Conservative Alliance (30% Seats)", unreal.Color(80, 120, 255, 255)),
        ("Social Democratic Front (20% Seats)", unreal.Color(255, 180, 50, 255)),
        ("Green & Ecological Union (15% Seats)", unreal.Color(50, 220, 100, 255))
    ]

    radii = [1200, 1700, 2200]
    seats_per_row = 12
    for r_idx, radius in enumerate(radii):
        for i in range(seats_per_row):
            angle = -75 + (i * (150.0 / (seats_per_row - 1)))
            rad = math.radians(angle)
            x = radius * math.cos(rad)
            y = radius * math.sin(rad)
            seat_pos = origin + unreal.Vector(x, y, 60 + (r_idx * 40))
            create_block(seat_pos, scale=unreal.Vector(1.2, 1.2, 1.2), mesh_shape="Cylinder", label=f"Republic_Parliament_Seat_R{r_idx}_S{i}")

    # Title & Dome Overhead
    create_3d_text(origin + unreal.Vector(0, 0, 900), "NATIONAL LEGISLATIVE ASSEMBLY\n(300 Seats - Constitutional Parliament)", scale=unreal.Vector(3.5, 3.5, 3.5), color=unreal.Color(255, 255, 255, 255), label="Republic_Parliament_Title")

def build_ministry_district():
    """Builds the 4 Major Ministry Buildings (Finance, Defense, Foreign Affairs, Interior)."""
    unreal.log("Building Ministry Quadrant Buildings...")
    center = unreal.Vector(0, 4500, 0)

    ministries = [
        ("MINISTRY OF FINANCE & BUDGET", unreal.Vector(-2500, 4500, 0), "Treasury, Taxation & Economy", unreal.Color(255, 215, 0, 255)),
        ("MINISTRY OF DEFENSE & MILITARY", unreal.Vector(2500, 4500, 0), "Armed Forces, Security & Readiness", unreal.Color(220, 60, 60, 255)),
        ("MINISTRY OF FOREIGN AFFAIRS", unreal.Vector(-2500, 7500, 0), "Diplomacy, Treaties & Alliances", unreal.Color(80, 160, 255, 255)),
        ("MINISTRY OF INTERIOR & INTELLIGENCE", unreal.Vector(2500, 7500, 0), "Public Safety, Demographics & Surveillance", unreal.Color(180, 80, 255, 255))
    ]

    for title, loc, subtext, color in ministries:
        # Building Structure
        create_block(loc + unreal.Vector(0, 0, 350), scale=unreal.Vector(12, 12, 7), mesh_shape="Cube", label=f"Republic_Bldg_{title.replace(' ', '_')}")
        # Roof Pediment
        create_block(loc + unreal.Vector(0, 0, 750), scale=unreal.Vector(13, 13, 1), mesh_shape="Cube", label=f"Republic_Roof_{title.replace(' ', '_')}")
        # Columns
        for cx in [-500, 500]:
            for cy in [-500, 500]:
                create_block(loc + unreal.Vector(cx, cy, 350), scale=unreal.Vector(1.2, 1.2, 7), mesh_shape="Cylinder", label=f"Republic_Col_{title.replace(' ', '_')}")
        # 3D Label
        create_3d_text(loc + unreal.Vector(0, -700, 850), f"{title}\n({subtext})", scale=unreal.Vector(2.5, 2.5, 2.5), color=color, label=f"Republic_Label_{title.replace(' ', '_')}")

def build_economic_resource_nodes():
    """Builds National Resource Nodes & Live Stat Indicators."""
    unreal.log("Building Economic Resource Nodes & Stat Indicators...")
    center = unreal.Vector(0, -4500, 0)

    nodes = [
        ("GOLD RESERVE TOWER", unreal.Vector(-3000, -4500, 0), "Treasury: $50,000,000", unreal.Color(255, 220, 50, 255)),
        ("INDUSTRIAL ENERGY GRID", unreal.Vector(-1000, -4500, 0), "Energy Output: 12.4 GW", unreal.Color(50, 200, 255, 255)),
        ("AGRICULTURAL GRANARY HUB", unreal.Vector(1000, -4500, 0), "Food Reserve: 850,000 Tons", unreal.Color(100, 255, 100, 255)),
        ("TECHNOLOGY & TRADE HUB", unreal.Vector(3000, -4500, 0), "Trade Volume: +$14.2M/mo", unreal.Color(220, 100, 255, 255))
    ]

    for title, loc, stat, color in nodes:
        # Tower Pillar
        create_block(loc + unreal.Vector(0, 0, 400), scale=unreal.Vector(4, 4, 8), mesh_shape="Cylinder", label=f"Republic_Node_{title.replace(' ', '_')}")
        # Glowing Crystal Top
        create_block(loc + unreal.Vector(0, 0, 880), scale=unreal.Vector(2.5, 2.5, 2.5), mesh_shape="Cone", label=f"Republic_Top_{title.replace(' ', '_')}")
        # 3D Text Indicator
        create_3d_text(loc + unreal.Vector(0, 0, 1050), f"{title}\n[{stat}]", scale=unreal.Vector(2.2, 2.2, 2.2), color=color, label=f"Republic_Stat_{title.replace(' ', '_')}")

    # Central Macroeconomic Indicator Dashboard Billboard
    create_block(center + unreal.Vector(0, -1000, 500), scale=unreal.Vector(20, 1, 8), mesh_shape="Cube", label="Republic_Macro_Dashboard_Board")
    create_3d_text(center + unreal.Vector(0, -1050, 550),
                   "NATIONAL MACROECONOMIC DASHBOARD\n"
                   "--------------------------------------------------\n"
                   "GDP Growth Rate: +3.2%  |  Inflation Rate: 2.1%\n"
                   "Public Approval: 68%    |  National Stability: 85%\n"
                   "Unemployment:    4.1%   |  Military Readiness: 92%",
                   scale=unreal.Vector(2.8, 2.8, 2.8), color=unreal.Color(0, 255, 200, 255), label="Republic_Macro_Dashboard_Text")

def build_faction_pedestals():
    """Builds Faction Loyalist Pedestals & Banners."""
    unreal.log("Building Political Faction Pedestals...")
    center = unreal.Vector(-3000, -1500, 0)

    factions = [
        ("POPULISTS", unreal.Vector(-4500, -2000, 0), "Support: 72%", unreal.Color(255, 80, 80, 255)),
        ("REFORMISTS", unreal.Vector(-3500, -2000, 0), "Support: 64%", unreal.Color(80, 200, 255, 255)),
        ("NATIONALISTS", unreal.Vector(-2500, -2000, 0), "Support: 58%", unreal.Color(120, 100, 255, 255)),
        ("CAPITALISTS", unreal.Vector(-1500, -2000, 0), "Support: 81%", unreal.Color(255, 215, 0, 255)),
        ("ENVIRONMENTALISTS", unreal.Vector(-500, -2000, 0), "Support: 50%", unreal.Color(50, 220, 100, 255))
    ]

    for name, loc, supp, color in factions:
        create_block(loc + unreal.Vector(0, 0, 150), scale=unreal.Vector(2.5, 2.5, 3), mesh_shape="Cylinder", label=f"Republic_Faction_{name}")
        create_3d_text(loc + unreal.Vector(0, 0, 380), f"{name}\n{supp}", scale=unreal.Vector(2, 2, 2), color=color, label=f"Republic_Faction_Text_{name}")

def build_scenario_and_media_stages():
    """Builds Scenario Presets Command Center and Press Briefing Stage."""
    unreal.log("Building Scenario & Press Conference Stages...")

    # Press Briefing Podium
    press_loc = unreal.Vector(3000, -1500, 0)
    create_block(press_loc + unreal.Vector(0, 0, 40), scale=unreal.Vector(8, 5, 0.4), mesh_shape="Cube", label="Republic_Press_Stage")
    create_block(press_loc + unreal.Vector(0, 0, 100), scale=unreal.Vector(1, 2, 1.5), mesh_shape="Cube", label="Republic_Press_Podium")
    create_3d_text(press_loc + unreal.Vector(0, 0, 250), "NATIONAL PRESS BRIEFING STAGE\n(PressConferenceService & Media Relations)", scale=unreal.Vector(2.2, 2.2, 2.2), color=unreal.Color(255, 255, 255, 255), label="Republic_Press_Text")

    # Scenario Selection Command Pillars
    scen_loc = unreal.Vector(3000, 1500, 0)
    scenarios = [
        ("FLEDGLING DEMOCRACY", unreal.Vector(2200, 1500, 0), unreal.Color(100, 255, 100, 255)),
        ("ECONOMIC CRISIS", unreal.Vector(3000, 1500, 0), unreal.Color(255, 100, 100, 255)),
        ("POST-WAR RECONSTRUCTION", unreal.Vector(3800, 1500, 0), unreal.Color(255, 200, 50, 255))
    ]
    for title, loc, color in scenarios:
        create_block(loc + unreal.Vector(0, 0, 200), scale=unreal.Vector(2, 2, 4), mesh_shape="Cube", label=f"Republic_Scenario_{title.replace(' ', '_')}")
        create_3d_text(loc + unreal.Vector(0, 0, 450), f"SCENARIO PRESET:\n{title}", scale=unreal.Vector(1.8, 1.8, 1.8), color=color, label=f"Republic_ScenText_{title.replace(' ', '_')}")

def build_preset_cameras():
    """Builds preset cameras for easy navigation inside Unreal Editor."""
    unreal.log("Setting up Preset Cameras...")

    cameras = [
        ("Cam_Overview", unreal.Vector(0, -9000, 6500), unreal.Rotator(-35, 90, 0)),
        ("Cam_PresidentOffice", unreal.Vector(-5000, -2000, 800), unreal.Rotator(-15, 90, 0)),
        ("Cam_ParliamentChamber", unreal.Vector(5000, -2200, 900), unreal.Rotator(-20, 90, 0)),
        ("Cam_MinistryDistrict", unreal.Vector(0, 1000, 2500), unreal.Rotator(-25, 90, 0))
    ]

    for name, loc, rot in cameras:
        spawn_actor(unreal.CineCameraActor, loc, rot, f"Republic_{name}")

def main():
    """Main execution entrypoint for building the Republic Game Unreal World."""
    unreal.log("===============================================================================")
    unreal.log("STARTING REPUBLIC GAME UNREAL ENGINE 3D WORLD BUILDER")
    unreal.log("===============================================================================")

    clear_existing_republic_actors()
    setup_environment_and_lighting()
    build_executive_workspace()
    build_legislative_assembly()
    build_ministry_district()
    build_economic_resource_nodes()
    build_faction_pedestals()
    build_scenario_and_media_stages()
    build_preset_cameras()

    unreal.log("===============================================================================")
    unreal.log("[SUCCESS] REPUBLIC GAME 3D ENVIRONMENT GENERATED IN UNREAL ENGINE LEVEL!")
    unreal.log("===============================================================================")

if __name__ == "__main__":
    main()
