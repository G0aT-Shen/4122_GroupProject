# 06 | One-Page Design Document

> Project: **Whisper of the Drowned Port** | Genre: Lovecraftian 2D pixel-art roguelike | Engine: Unity 6000.6.2f1 (2D URP)
> Method: A Stone Librande-style one-page design (see the lecture notes *Game Design Process*, pp. 50-52), combining text and diagrams to communicate the overall concept and system relationships on one page.
> **This is the primary course deliverable in one-page format.** Full details are in `00_游戏企划书_主文档.md` and subdocuments `01-05`.

---

## Core Experience

> Repeatedly weigh power against sanity in a "the stronger you get, the madder you become" tension. Power and sanity cannot both be maximized. Eventually, you can no longer see the god you must kill.

---

## Core Loop (In-Run / Between Runs)

### In-Run Loop (One Attempt)

1. **Enter a room** -> resolve a **combat encounter or event**.
2. **Take the room reward.** Combat rooms offer a choice of 1 out of 3 boons. Other room types offer prosthetics or supplies appropriate to that room.
3. **Choose a branch** on the node map. Safe rooms restore San; high-risk rooms offer better rewards.
4. **Make risk decisions:** balance safety and recovery against the greater rewards of dangerous rooms.
5. **Open the progression panel.** The first 3 nodes are a shielded period: the Boss route is not shown.

| Progression condition | Boss route and next action |
|---|---|
| First 3 nodes | Boss route hidden. Continue to a normal node. |
| After the shielded period, San >= 40 | Show **Go to Boss Room**. Choosing it starts a three-phase Boss fight, ending in victory or player death. Declining it continues to a normal node. |
| After the shielded period, San < 40 | Boss route remains invisible. Continue through normal nodes and reopen the panel after recovering San. |

### Between-Run Loop (Permanent Growth + Persistence)

**Death / return to hub** -> clear run-only state and settle **Oracular Fragments** -> write the meta-progression JSON save -> unlock permanent growth (prosthetic templates / starting boon pool / higher San cap / Whisper Fragments) -> load the save after restart -> return to Floor 1.

---

## How the Three Core Systems Relate (San / Boons / Prosthetics)

**The triangle balances power, sanity, and access:** boons are powerful but consume San during a run; prosthetics grant lasting templates and combat options but lower the San cap; San determines whether the Boss route can be seen (San >= 40).

| System | Role | Benefit | Cost | Feedback horizon |
|---|---|---|---|---|
| **San (Sanity)** | Resource + access gate | Determines whether the Boss route can be seen | Lost when taking hits or choosing strong boons. Restores through rest rooms (+30), sedatives (+15), and boon effects. | Short + medium term |
| **Boons** | In-run build | Burst power; three rarity tiers | Consume San (a strong boon costs -10 San). | Medium term |
| **Prosthetics** | Meta templates + in-run build | Template unlocks, combat power, and move unlocks | Lower the San cap / humanity. | Medium + long term |

> **Design guardrail:** If "all prosthetics" or "all boons" becomes the dominant strategy, first increase the limb-penalty coefficient rather than weakening boons.

### San Recovery Routes

| Route | Recovery |
|---|---|
| Rest room | +30 (at least 1 per floor, connected to the direct route toward the Boss) |
| Item: Sedative | +15 |
| Divine boon: Light That Breaks the Fog (Sui Ri) | +6 |
| Divine boon: Dark Tide (Shi Yuan) | +3 every 5 kills |
| Room event (Should) | Once implemented, may restore +10 / +15 / +20 / +25. Not included in the Must baseline. |
| Elite kill | +5 |
| Prosthetic upgrade | Improves San resistance (reduces San loss); it is not direct recovery. |

---

## MDA: Three Layers

| Layer | Content |
|---|---|
| **Mechanics** | San values; up to 3 prosthetic slots; choose 1 of 3 boons; branching room map; Boss access threshold (San >= 40). |
| **Dynamics** | Repeatedly trade "more power" against "preserve sanity"; build synergies; death drives narrative unlocks. |
| **Aesthetics** | Sensation (pixel art / fog / whispers), challenge, exploration, narrative, and the discomfort of self-alienation. |

---

## Core Verbs (9, Kept Under Control)

**Move / Dash-Dodge / Basic Attack Combo / Use Active Skill / Interact / Choose / Equip Prosthetic / Use Item / Upgrade Prosthetic**

Aligned with lecture notes pp. 39-40: a "verb" is an operative action, and the number should stay controlled. Depth comes from **one verb enabling multiple actions** (for example, Dash -> double dash) and **combining verbs** (for example, Dash + Basic Attack = dash attack), not from continually adding verbs. Any new system that cannot fit these 9 verbs must first be cut or rewritten as a combination.

---

## Scope Tiers (Must / Should / Could)

| Tier | Content |
|---|---|
| **Must (required for the demo)** | One floor with a random branching map; one floor-ending Boss; 3 deities (6 boons each, 18 total); boon rarity (base weights 60% / 30% / 10%, adjusted according to document 02); San system including the Boss gate; basic prosthetics (3 slots); complete in-run and between-run loops. |
| **Should (if time allows)** | One event-room type with San-recovery choices; narrative fragments from Whisper Fragments. |
| **Could (if capacity remains)** | Dual boons; full deity bonds (schedule after six weeks); a fourth deity; prosthetic overload branch; environmental story objects; achievements / codex. |

---

## Target Audience

**Experienced roguelike players, leaning hardcore.** The primary appeal is to **Achievers**, with **Explorers** as the secondary audience. It is single-player, with deliberately limited appeal to **Killers / Socializers** (co-op and PvP are omitted). The San gate and the failure state of "not seeing the Boss" rely on high frustration tolerance, so the design includes buffers: free recovery through the Guardian of the Deep's whisper, at least one guaranteed rest room, and Sanity collapse that does not wipe the entire run. Full audience segmentation and the Bartle cross-matrix are in `01_概念与世界观.md`, section 5.

> **Vertical-slice first-floor tutorial, with no text:** Under fixed conditions (San cap 100; no additional damage taken, domain drain, or active boon consumption), node 1 triggers a -10 San anomaly. Nodes 2 and 3 each offer 3 strong boon cards; choose 1, costing -10 San. The node-3 elite causes a net loss of 21 San and triggers another -10 San anomaly. At the third progression panel, San is 39 and the Boss option is invisible. The node-4 rest room restores +30 (San becomes 69), so the Boss option is visible again at the next panel (see documents 03 / 05).

---

## Visual Anchors

**Imagery:** fog-locked harbor city / rusted prosthetics / whispering runes / faded tides / light through a rift (unique to the Boss room).

**Palette (selected):** Abyss Indigo `#0E1420` / Night Fog Blue `#1C2637` / Masonry Gray-Blue `#2E3B4E` / Bone White `#D9D2C0` / Gaslight Orange `#E8933C` / Divine Gold `#F2C879` / Collapse Magenta `#C4306B`.

**Specifications:** CA-01 uses a **96 x 128 base character form / 256 x 160 animation canvas / PPU 48**; enemies target species-specific canvases at **PPU 48**; map visuals use **PPU 48**, with **16 x 16 reserved for the logical grid**. The entrance, first combat room and 11 expansion environments use PPU 48. Final enemy art and complete gameplay validation remain unfinished. UI motion is restrained (only 80-120 ms fades and movement; no flashing or endless glow loops).

---

## One-Sentence Differentiation

**You actively trade away San cap for power through prosthetics. Once sanity falls below the threshold, you can no longer "see" the Boss you must kill; failure changes from "I cannot beat it" to "I cannot see it."**

---

*This one-page document is the primary course deliverable. Demo-frozen values are governed by the main document 00 and subdocuments 01-05; later changes must be made through a change log.*
