# Using Bannerlord Data Library from a mod

This guide describes the unreleased 0.1.0 development target. Its API may
change before the first release.

BDL gives a single-player mod read-only snapshots of game objects. Enabling
it adds no menus or commands. Your code decides when to inspect equipment and
what to do with the result. Troop Classifier 0.4.0 is independent of BDL.
Use BDL for questions like “does this kit include a sling and matching stones?”
and Troop Classifier for “which tactical role should this soldier have?”

## Connect a consumer

1. Install the [built module](README.md#build-and-install) on the development
   machine. Its manifest should be at
   `Modules/BannerlordDataLibrary/SubModule.xml`. Enable Native and SandBoxCore,
   then BDL, then your mod.
2. In a .NET Framework 4.7.2 mod project with Bannerlord references, define
   `BannerlordRoot` as the game installation directory and add this reference
   inside the project. Keep one copy of the library in its own module.

```xml
<ItemGroup>
  <Reference Include="BannerlordDataLibrary">
    <HintPath>$(BannerlordRoot)\Modules\BannerlordDataLibrary\bin\Win64_Shipping_Client\BannerlordDataLibrary.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

3. In your module's `SubModule.xml`, put this entry inside `DependedModules`.
   The project reference handles compilation. The manifest tells the launcher
   which module provides the assembly at runtime.

```xml
<DependedModule Id="BannerlordDataLibrary" DependentVersion="v0.1.0" Optional="false" />
```

## First integration

Call these helpers on the game thread after item usage data is initialized.
Pass a troop from a campaign roster or an agent from a running mission.

```csharp
using System.Linq;
using BannerlordDataLibrary;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

public static class EquipmentQueries
{
    public static bool CanSpawnWithBluntShieldKit(BasicCharacterObject troop)
    {
        return CharacterInfo.From(troop).BattleLoadouts.Any(kit =>
            kit.HasShield && kit.MeleeDamageTypes.HasAny(DamageKinds.Blunt));
    }

    public static bool? HasLauncherAmmo(Agent agent)
    {
        if (agent.Equipment == null)
            return null;

        return WeaponLoadout.FromCurrent(agent).HasCompatibleAmmo;
    }

    public static bool HasOnlyBluntAttacks(Equipment equipment)
    {
        return EquipmentInfo.From(equipment).AllDamageTypes.IsOnly(DamageKinds.Blunt);
    }
}
```

The first query requires both facts in one kit. A troop with a shield and
sword in one variant and a two-handed mace in another fails that test.
Use `kits.Count > 0 && kits.All(...)` when every variant must qualify.
The variant list preserves duplicates and falls back to character equipment
when there are no battle kits. Counts describe the available data, not odds.

## Choose the smallest snapshot that answers the question

| Input | Call | What you get |
| --- | --- | --- |
| Character | `CharacterInfo.From(troop)` | ID, culture ID, level, nullable campaign tier, hero and mounted flags, native formation and all battle kits |
| One equipment set | `EquipmentInfo.From(equipment)` | Weapon queries plus item IDs by slot, mount, harness, base and modified rider armour |
| Live mission weapons | `WeaponLoadout.FromCurrent(agent)` | Four primary slots, current stack and loaded ammo data, weapon families and damage |
| Whole agent | `AgentInfo.From(agent)` | Nullable character, spawn and live weapon snapshots, current mount state and nullable launcher ammo status |
| Weapon item | `WeaponInfo.From(item)` | ID, name, nullable primary usage, all usages and javelin identification source |
| Armour element | `ArmorInfo.From(element)` | Base and modified head, body, arm and leg values and totals |
| Mount item | `MountInfo.From(item)` | Monster ID, speed, maneuver, charge damage, hit points, rideable and pack flags |

Snapshots retain their captured values. Reuse a snapshot for related queries
and capture again after a change. Reading a whole agent also walks its
character variants. Prefer the live weapon query inside an ammo check.
Direct factories reject null input. Check mission equipment before calling
`FromCurrent`, and check the item's armour or horse component before calling
the corresponding specialized factory. Missing components raise
`ArgumentException`. A campaign tier can be absent on a basic character.

### Weapons and ammunition

- Use `kit.Has(WeaponClass.Sling)` or `kit.HasSling` for possession.
  `HasCompatibleAmmo` means at least one launcher has matching ammunition
  in another stack or already loaded. A bow with bolts alone returns false.
  A crossbow with its last bolt loaded can still return true.
- A false result also covers agents with no launcher. Check launcher presence
  before interpreting false as depletion. A null `AgentInfo.HasAmmunition`
  means live equipment was unavailable. A thrown stack can deal ranged
  damage while launcher ammunition is false.
- `Weapons` lists occupied primary slots. Each entry has a slot, a weapon,
  nullable `RemainingAmount`, `LoadedAmmo` and `LoadedAmount`. Template
  quantities are unknown. Inspect live consumable amounts for depletion.
- Inspect `Weapon.Usages` for alternate attacks. Each usage exposes class,
  ammo class, flags, restrictions, attack types, damage, speeds, length,
  handling and accuracy. Weapon and mount stats are base values. Passive
  polearm flags identify couch and brace support. A usage flag alone cannot
  tell you whether the rider can perform the move right now.
- `JavelinStacks` counts slots once across alternate usages.
  `Weapon.JavelinSource` distinguishes usage evidence from the generated ID
  fallback. A thrown-polearm usage excludes the item from ordinary javelins.

### Damage and uncertainty

`MeleeDamageTypes`, `RangedDamageTypes` and their union `AllDamageTypes`
describe equipment capabilities including backup weapons. The game supplies
the damage types. Attack choice, skills and combat bonuses are outside this
calculation.

| Kit | Melee | Ranged | All damage exclusively blunt? |
| --- | --- | --- | --- |
| Mace | Blunt | Empty | Yes |
| Cutting sword with piercing thrust | Cut and Pierce | Empty | No |
| Mace, bow and piercing arrows | Blunt | Pierce | No |
| Mace and unidentified weapon with no usages | Blunt, incomplete | Incomplete | No |

`HasAny(Cut | Pierce)` tests for either known flag, using the
`DamageKinds` enum. `IsOnly` requires a complete, nonempty exact match.
A missing usage list makes both sets incomplete. An invalid projectile
type marks ranged damage incomplete. Check `IsComplete` before treating
absence as proof that an attack type is impossible.

## Verify an integration

Run [Test-Library.ps1](Test-Library.ps1) after a Release build. In a mission,
inspect a loaded launcher, use its final shot, and take a fresh snapshot.
Check the live result again after resupply. Compare `SpawnEquipment.HasMount`
with `IsMounted` after dismounting. If the values seem frozen, check whether
the consumer reused an old snapshot. If the launcher reports a missing
dependency, check the folder layout, module ID and load order first.

The [roadmap](ROADMAP.md) tracks proposed extension methods and subscriptions.
The current development build uses the snapshot calls above.
