# Bannerlord Data Library roadmap

These are planned additions to the initial snapshot implementation. BDL reports
game state. Consumers decide which troops to track and how to react.

## Before the first release (0.1.0 target) — opt-in extension methods

Ship convenience queries alongside snapshots. Put extensions in
`BannerlordDataLibrary.Extensions` so importing the core namespace alone
does not introduce new method candidates. Keep the snapshot and static APIs
available for explicit calls and for reading multiple fields at once.

| Proposed call | Meaning |
| --- | --- |
| `agent.HasAmmo()` | A launcher has compatible carried or loaded ammunition. A thrown stack alone does not qualify. |
| `agent.HasShield()` | A shield is present in current weapon slots. |
| `agent.GetMeleeDamageTypes()` | The current loadout's melee damage set, including completeness. |
| `character.GetBattleLoadouts()` | Preserve every variant and the existing equipment fallback. |
| `character.CanSpawnWithShield()` | At least one enumerated battle kit has a shield. |
| `item.IsCouchable()`, `item.IsBraceable()` | Any usage meets the existing passive polearm flag criteria. |
| `item.GetDamageTypes()` | Report intrinsic attack types. Resolve launcher and ammunition combinations only at loadout scope. |

Use the existing `agent.HasMount` property for current mount state. Preserve
unknown ammunition state when mission equipment is unavailable, consistent
with `AgentInfo.HasAmmunition`. Never interpret missing data as depletion.
Share the underlying predicates with snapshots. A single ammo query should
avoid constructing a character profile, enumerating variants or allocating
a complete loadout. Check native helpers against BDL semantics before reuse.

### Compatibility gate

The installed v1.5.7 assemblies expose `MissionEquipment.HasShield()` and
a slot-specific `MissionEquipment.HasAmmo(...)`. The proposed receiver is
`Agent`. No matching instance signatures surfaced on the proposed receivers
in the local check. An imported extension from another mod can still make a
call ambiguous, and a future matching game instance method takes precedence
when a consumer recompiles.

- [ ] Compile consumer examples with and without the opt-in namespace against
      supported assemblies. Include a competing extension and verify the
      explicit static call works. Rename or defer any conflicting helper.
- [ ] Check query parity with snapshots for missing equipment, empty quivers,
      loaded last shots, incompatible ammunition, throwing stacks, alternate
      weapon usages and variants. Measure allocations on repeated calls.
- [ ] If the first public contract has already shipped, choose the next
      version according to the compatibility impact.

## Follow-up minor release — mission state subscriptions

Prototype a mission-scoped observer in BDL. Share read-only observations
across mods while leaving formation assignment, orders and eligibility rules
in consumers. Keep direct queries usable without subscribing.

| Notification | Detection strategy |
| --- | --- |
| `MountStateChanged` | Use `MissionBehavior.OnAgentMount` and `OnAgentDismount`. Verify forced dismount and mount death. |
| `AmmoAvailabilityChanged` | Use `OnAgentShootMissile` to queue the shooter for a state check after equipment settles. Detect both depletion and replenishment. |

A shot is a reason to check an agent. It cannot establish remaining ammo on
its own. The inspected public v1.5.7 mission callbacks did not expose a
general ammo-change event. Verify callback timing and coverage in game.

- [ ] Allow subscribers to register relevant agents and request an initial
      reading. Return a disposable subscription. Track agents once across
      subscribers and stop observations when the final subscriber leaves.
- [ ] Coalesce multiple signals per agent per tick. Compare previous and
      current known values and emit one transition with the agent and both
      values. Skip unknown samples. Deliver on the mission thread.
- [ ] Reconcile tracked agents in bounded batches for pickups, drops, weapon
      swaps, resupply and missed callbacks. Include depleted agents so a refill
      is observable. Avoid full-team scans and idle work without subscribers.
- [ ] Remove references on agent removal and mission teardown. Test late
      subscriptions, reinforcements, multiple listeners and unsubscribe
      during delivery. Verify zero observations with no active subscriptions.

### Formation Manager pilot

The current `MissionTroopReassignmentBehavior` uses mount callbacks already.
While enabled with full battle command and the player active, it walks
`Mission.PlayerTeam.ActiveAgents` every three seconds of mission time. It
filters to eligible managed troops in native ranged classes before calling
`ContainsNonConsumableRangedWeaponWithAmmo()`. The scan also runs when
out-of-ammo reassignment is disabled. The existing path can retry reassignment
on later scans even after logging depletion once.

Compare this baseline with one and multiple subscribers. Measure agents checked,
elapsed time, allocations, missed transitions and detection latency in a large
battle. Verify last-shot reloads, pickup after depletion and dismount orders.
Keep retries for temporarily blocked moves in Formation Manager. Decide
explicitly whether native Infantry slingers qualify. Adopt subscriptions once
the pilot demonstrates correct transitions and a measurable benefit.

## Planned — modifier-adjusted weapon elements and campaign mechanics queries

Extend BDL's read-only snapshot surface so campaign and inventory mods can share
verified item, modifier, troop-tree, and model calculations instead of
duplicating reflection or raw component queries across repositories:

- **`EquipmentElement` weapon and mount snapshots:** Complement `ArmorInfo.From(EquipmentElement)`
  with modifier-adjusted weapon, shield, projectile, and mount snapshots across
  primary and alternate usages (modified damage, speed, handling, shield hit
  points, stack count, item quality, and base versus modified item value).
- **Troop upgrade and herd/mount classification helpers:** Expose read-only
  upgrade-path inspection and rideable/pack/livestock classification facts
  consumable by recruitment, mount, and herding planners without embedding
  mod-specific policy.
- **Read-only smithing and campaign model observations:** Centralize side-effect-free
  inspection of smithing XP (free-build, order, smelting, refining), energy
  costs, smelting material outputs, part research, transient candidate-item
  evaluation, and version-guarded quality probability distributions in one
  tested module when a campaign is active, preserving null/unavailable semantics
  outside campaign mode.
