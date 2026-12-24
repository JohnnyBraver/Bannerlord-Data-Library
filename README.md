# Bannerlord Data Library

**Development target — 0.1.0 (unreleased).** The manifest and project declare
the next intended release version. A release is identified by a version tag
and published release notes. The first release is on hold until the planned
initial work is verified.

Commits on `main` can share the target version while development continues.
Use the release tag to identify a shipped build. Until then, record the commit
SHA when testing or reporting an issue.

Read-only single-player module for inspecting Bannerlord characters, equipment
and agents. Consumers own tactical roles, formation assignments and upgrade
policy. BDL registers no gameplay behaviors and writes no save data.

Start with the [developer guide](DEVELOPER.md) for project setup, C# examples,
query semantics and troubleshooting.

See the [roadmap](ROADMAP.md) for planned extension methods and mission state subscriptions.

## Build and install

Use the .NET 8 SDK and PowerShell 7. The assembly targets .NET Framework 4.7.2.
Clone this repository as `Bannerlord-Data-Library` beside the other repositories
in [Bannerlord-Dev-Environment](https://github.com/JohnnyBraver/Bannerlord-Dev-Environment).
Configure the installed game in the environment's ignored `config/local.props`.
From this repository, run

```powershell
../scripts/build.ps1 -Repository .
../scripts/test.ps1 -Repository .
```

For standalone builds, set `BannerlordGameBin` to the installed game's
`bin/Win64_Shipping_Client` directory in your shell and run

```powershell
dotnet build -c Release
./Test-Library.ps1
```

Copy the complete `bin/Release/BannerlordDataLibrary` directory into the game's
`Modules` folder. Enable it after Native and SandBoxCore and before consumers.
Reference the staged DLL with Copy Local disabled. Declare this dependency
inside the consumer's SubModule.xml DependedModules element.

```xml
<DependedModule Id="BannerlordDataLibrary" DependentVersion="v0.1.0" Optional="false" />
```

## Release tooling

Ordinary pushes run version consistency checks only. To prepare the first
release, finish the agreed initial scope, run the Release build and tests,
verify in game, and write the `0.1.0` changelog entry. Tag and publish only when
the release is explicitly approved.

From this repository in PowerShell 7.3+, run
`../scripts/package.ps1 -Repository . -OutputDirectory ../.tmp/packages`
to preview the library ZIP without deploying. The [environment scripts](https://github.com/JohnnyBraver/Bannerlord-Dev-Environment#check-tag-and-package-a-module)
recognize the root manifest. Record each release in CHANGELOG.md under a
heading such as `## [v0.1.0]` before tagging.

## Queries

```csharp
using BannerlordDataLibrary;
using System.Linq;

var troop = CharacterInfo.From(character);
var hasBluntShieldKit = troop.BattleLoadouts.Any(kit =>
    kit.HasShield && kit.MeleeDamageTypes.HasAny(DamageKinds.Blunt));

var spawn = EquipmentInfo.From(agent.SpawnEquipment);
var live = WeaponLoadout.FromCurrent(agent);
var stillHasAmmo = live.HasCompatibleAmmo;
```

- CharacterInfo keeps every battle variant, falling back to character equipment
  when no battle variants exist. Tier is nullable outside campaign characters.
  Variant counts describe coverage. Mission selection and weighting can vary.
- EquipmentInfo records item IDs, mount, harness and summed rider armour before
  and after item modifiers. WeaponLoadout inspects the four primary slots.
  WeaponInfo exposes the primary usage and all alternate usages. Weapon and
  mount statistics are base values. ArmorInfo accepts an armour element.
- AgentInfo.From(agent) captures character, spawn kit, current mission weapons
  and current mounted state together. Missing sources are null. Refresh after
  equipment changes. Use WeaponLoadout.FromCurrent for just the live weapons.
  Read game objects on the game thread after item usage data is initialized.
- Damage sets describe available equipment attacks. They include backup
  weapons and ignore AI preference, skills, stance and combat damage bonuses.
  Launchers use carried or loaded compatible projectile types. A thrown stack
  supplies its own projectile. HasCompatibleAmmo and AgentInfo.HasAmmunition
  refer to launchers. Thrown stacks have their own remaining amounts.
- HasAny tests known types. IsOnly requires an exact, complete, nonempty set.
  Missing usage lists and invalid damage types mark results incomplete.
  The library relies on the damage types exposed by the engine.
- JavelinSource distinguishes usage matches from generated item ID fallbacks.
  A thrown polearm usage takes precedence over either match. Couch and brace
  checks use passive polearm usage flags and the corresponding mount restriction.

The test script checks the staged entry point and version, then constructs
equipment using the installed game assemblies. In-game smoke checks should
cover loading a mission, mounted and dismounted snapshots, loaded ammunition
after the last quiver runs out, and armour with item modifiers.

## Compatibility

Version BDL independently of its consumers. Additive queries are minor releases.
Corrections to documented behavior are patches. Changes to established meanings
or public signatures require a major release.
