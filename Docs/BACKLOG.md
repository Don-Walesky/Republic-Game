# Republic Game - Backlog

> [!NOTE]
> **Canonical Notice**: This backlog reflects internal development issue tracking and must be interpreted in alignment with the authoritative **[10-Wave Delivery Model](file:///c:/Users/WALE/Republic%20-%20Game/Republic-Game/Docs/Roadmap/README.md)** and the **[Revised Republic Design](file:///c:/Users/WALE/Republic%20-%20Game/Republic-Game/Docs/Gameplay%20Philosophy/Design%20Principles.md)**.
> Multiplayer is a foundational architectural property from day one; the official currency is REPU (`R`); and the country itself is the central simulation object.

## Backlog Structure
Hierarchical breakdown: Epic → Feature → Issue

---

## EPIC 1: Foundation
**Purpose:** Establish the technical foundation of Republic.
**Status:** In Progress

### Feature 1.1: Project Infrastructure
- [ ] Issue 1.1.1: Repository documentation
- [ ] Issue 1.1.2: Project folder structure
- [ ] Issue 1.1.3: Technical Design Document (TDD)
- [ ] Issue 1.1.4: Architecture Decision Records (ADRs)
- [ ] Issue 1.1.5: Coding standards & guidelines

### Feature 1.2: Core Engine Systems
- [ ] Issue 1.2.1: Game bootstrap system
- [ ] Issue 1.2.2: Logging system
- [ ] Issue 1.2.3: Configuration manager
- [ ] Issue 1.2.4: Event bus / event system
- [ ] Issue 1.2.5: Time simulation engine
- [ ] Issue 1.2.6: Save/load framework

---

## EPIC 2: Simulation Engine
**Purpose:** Build the core simulation that models world state, entities, and interactions.
**Status:** Planned

### Feature 2.1: Entity Framework
- [ ] Issue 2.1.1: World manager
- [ ] Issue 2.1.2: Country entity definition (central simulation object)
- [ ] Issue 2.1.3: Government entity definition
- [ ] Issue 2.1.4: REPU currency entity system (R symbol, sovereign treasury)

### Feature 2.2: Economy Simulation
- [ ] Issue 2.2.1: Economic model design
- [ ] Issue 2.2.2: Supply & demand system
- [ ] Issue 2.2.3: Trade system
- [ ] Issue 2.2.4: Budget management

### Feature 2.3: Governance System
- [ ] Issue 2.3.1: Government structure framework
- [ ] Issue 2.3.2: Law & policy system
- [ ] Issue 2.3.3: Legislative process
- [ ] Issue 2.3.4: Executive actions

### Feature 2.4: Diplomacy Engine
- [ ] Issue 2.4.1: Diplomatic relations system
- [ ] Issue 2.4.2: Treaty negotiation
- [ ] Issue 2.4.3: Alliance management
- [ ] Issue 2.4.4: Conflict resolution

---

## EPIC 3: Data Architecture
**Purpose:** Define data models and persistence layers.
**Status:** Planned

### Feature 3.1: Data Models
- [ ] Issue 3.1.1: Entity data models
- [ ] Issue 3.1.2: State data models
- [ ] Issue 3.1.3: Relationship data models

### Feature 3.2: Save System
- [ ] Issue 3.2.1: Save file format design
- [ ] Issue 3.2.2: Save serialization
- [ ] Issue 3.2.3: Load deserialization
- [ ] Issue 3.2.4: Save slot management

### Feature 3.3: Database Integration
- [ ] Issue 3.3.1: Database schema
- [ ] Issue 3.3.2: ORM/query layer
- [ ] Issue 3.3.3: Migration system

---

## EPIC 4: Networking & Multiplayer Transport
**Purpose:** Implement live client-server network transport and session synchronization (Wave 9), built on the multiplayer-first world and domain models established from Wave 0.
**Status:** Planned

### Feature 4.1: Networking Architecture
- [ ] Issue 4.1.1: Network protocol design
- [ ] Issue 4.1.2: Client-server communication
- [ ] Issue 4.1.3: Session management
- [ ] Issue 4.1.4: State synchronization

### Feature 4.2: Multiplayer Systems
- [ ] Issue 4.2.1: Player management
- [ ] Issue 4.2.2: Turn system
- [ ] Issue 4.2.3: Conflict resolution (simultaneous actions)

### Feature 4.3: Security & Anti-Cheat
- [ ] Issue 4.3.1: Authentication system
- [ ] Issue 4.3.2: Server-side validation
- [ ] Issue 4.3.3: Anti-cheat measures

---

## EPIC 5: AI Architecture
**Purpose:** Implement AI for NPCs and autonomous systems.
**Status:** Planned

### Feature 5.1: NPC Behavior
- [ ] Issue 5.1.1: NPC behavior tree system
- [ ] Issue 5.1.2: Decision-making framework
- [ ] Issue 5.1.3: Learning system

### Feature 5.2: AI Systems
- [ ] Issue 5.2.1: Economic AI
- [ ] Issue 5.2.2: Diplomatic AI
- [ ] Issue 5.2.3: Military AI

---

## EPIC 6: World Generation
**Purpose:** Procedural generation of nations and game worlds.
**Status:** Planned

### Feature 6.1: Procedural Generation
- [ ] Issue 6.1.1: World generation algorithm
- [ ] Issue 6.1.2: Country generation
- [ ] Issue 6.1.3: Resource distribution
- [ ] Issue 6.1.4: Geopolitical placement

### Feature 6.2: Map System
- [ ] Issue 6.2.1: Map representation
- [ ] Issue 6.2.2: Territory system
- [ ] Issue 6.2.3: Border management

---

## EPIC 7: Gameplay Systems
**Purpose:** Implement player-facing gameplay mechanics.
**Status:** Planned

### Feature 7.1: Campaign & Elections
- [ ] Issue 7.1.1: Campaign system
- [ ] Issue 7.1.2: Election mechanics
- [ ] Issue 7.1.3: Public opinion system

### Feature 7.2: Governance
- [ ] Issue 7.2.1: Governance UI
- [ ] Issue 7.2.2: Policy implementation
- [ ] Issue 7.2.3: Government actions

### Feature 7.3: Global Influence
- [ ] Issue 7.3.1: Influence mechanics
- [ ] Issue 7.3.2: Soft power system
- [ ] Issue 7.3.3: Cultural influence

---

## Implementation Workflow

For each Issue:

```
Issue Created
    ↓
Features Detailed in Issue Description
    ↓
AI Prompt Generated (via Unity AI)
    ↓
Code Implementation
    ↓
Code Review (PR)
    ↓
Merge to Main
```

---

## Labels Reference
- `epic` – Epic-level work
- `feature` – Feature-level work
- `bug` – Bug fixes
- `documentation` – Documentation work
- `investigation` – Research/exploration
- `blocked` – Blocked by another issue
- `priority:high` – High priority
- `priority:medium` – Medium priority
- `priority:low` – Low priority

---

## Delivery Milestones (Aligned with Canonical 10 Waves)
- **Wave 0-2 (Core Foundation & World Simulation):** Headless .NET core, WAT clock, country entities, REPU currency, National Yield engine
- **Wave 3-6 (Domestic Governance & Economy):** Campaign, cabinet appointments, REPU economy & development, legislature
- **Wave 7-9 (Defense, Diplomacy & Live Networking):** Military, sovereign diplomacy & treaties, live multiplayer transport
- **Live Operations:** Polish, persistent multi-country balance, community scenarios


## Living World

Track [P0 defects A1-A4, verification and P1-P3 dependencies](Architecture/living-world.md). Start with narrative validation and financial regression tests.

### Living World progress

- A2 host settlement and replay tests implemented. Connect authenticated sessions, country inbox, follow-up scheduling and public outcomes.
- A3 world episode suppression, fiscal reserve conservation and slot restoration implemented. Move global indicators to sovereign inputs and expose reserve management.
- A4 rival targeting and national charges implemented in simulation. Verify reconnection, proposal expiry, country mail routing and host integration.
- A1 remains open. NationalStrengthTests asserts treasury-only scaling and zero diplomatic and military contributions for newly founded countries. Preserve the founding regression cases. Define the transition to observed performance, validate recognized counterparties, fulfilled agreements, branch readiness, equipment and sustained funding, and display the evidence and sample period before ranking.

### Closed office follow-up

- A1 measured scoring implemented with explicit founding estimates. Tune thresholds and replace proxies as verified logistics, reputation and workforce activity become available.
- Verify Linux ARM64 startup, Caddy HTTPS, backups, restore and rollback on a staging VM. Test 10, 25, 50, 100 and 150–200 clients only after adding trade, communication and registration to the existing five-client test.
- Extend the invite-only online agenda to additional crises, full campaign onboarding, authority transitions and offline economic progression. Address per-player rate limiting behind the proxy before expanding.
