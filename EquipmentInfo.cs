using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordDataLibrary;

public sealed class EquippedWeapon
{
    public EquipmentIndex Slot { get; }
    public WeaponInfo Weapon { get; }
    public int? RemainingAmount { get; }
    public WeaponInfo? LoadedAmmo { get; }
    public int LoadedAmount { get; }

    internal EquippedWeapon(EquipmentIndex slot, WeaponInfo weapon, int? remaining = null,
        WeaponInfo? loadedAmmo = null, int loadedAmount = 0)
    {
        Slot = slot;
        Weapon = weapon;
        RemainingAmount = remaining;
        LoadedAmmo = loadedAmmo;
        LoadedAmount = loadedAmount;
    }
}

public class WeaponLoadout
{
    public IReadOnlyList<EquippedWeapon> Weapons { get; }
    public DamageSet MeleeDamageTypes { get; }
    public DamageSet RangedDamageTypes { get; }
    public DamageSet AllDamageTypes => MeleeDamageTypes | RangedDamageTypes;
    public int ShieldCount { get; }
    public int JavelinStacks { get; }
    public bool HasCompatibleAmmo { get; }
    public bool HasShield => ShieldCount > 0;
    public bool HasBow => Has(WeaponClass.Bow);
    public bool HasCrossbow => Has(WeaponClass.Crossbow);
    public bool HasSling => Has(WeaponClass.Sling);
    public bool HasPolearm => Weapons.Any(w => w.Weapon.Usages.Any(u => u.IsPolearm));
    public bool HasThrowingWeapon => Weapons.Any(w => w.Weapon.Usages.Any(u => u.CanThrow));
    public bool Has(WeaponClass weaponClass) =>
        Weapons.Any(w => w.Weapon.Usages.Any(u => u.Class == weaponClass));

    internal WeaponLoadout(List<EquippedWeapon> weapons)
    {
        Weapons = weapons.AsReadOnly();
        var melee = new DamageSet(DamageKinds.None, true);
        var ranged = new DamageSet(DamageKinds.None, true);
        foreach (var slot in weapons)
        {
            var item = slot.Weapon;
            if (item.IsJavelin)
                JavelinStacks++;
            if (item.Usages.Any(u => u.IsShield))
                ShieldCount++;
            if (slot.RemainingAmount == 0 && item.Usages.Any(u => u.IsConsumable))
                continue;
            if (item.Usages.Count == 0)
            {
                melee = melee.Incomplete();
                ranged = ranged.Incomplete();
            }

            foreach (var usage in item.Usages)
            {
                if (usage.IsAmmo || usage.IsShield)
                    continue;
                if (usage.CanSwing)
                    melee = melee.Add(usage.SwingDamageType);
                if (usage.CanThrust)
                    melee = melee.Add(usage.ThrustDamageType);
                if (usage.IsLauncher)
                {
                    if (slot.LoadedAmount > 0 && slot.LoadedAmmo == null)
                        ranged = ranged.Incomplete();
                    foreach (var projectile in CompatibleAmmo(usage.AmmoClass, slot))
                    {
                        HasCompatibleAmmo = true;
                        ranged = ranged.Add(projectile.ThrustDamageType);
                    }
                }
                else if (usage.CanThrow)
                    ranged = ranged.Add(usage.ThrustDamageType);
                else if (usage.IsRanged)
                    ranged = ranged.Incomplete();
            }
        }
        MeleeDamageTypes = melee;
        RangedDamageTypes = ranged;
    }

    private IEnumerable<WeaponUsage> CompatibleAmmo(WeaponClass required, EquippedWeapon launcher)
    {
        foreach (var slot in Weapons)
        {
            if (slot.RemainingAmount == 0)
                continue;
            foreach (var usage in slot.Weapon.Usages)
                if (usage.IsAmmo && usage.Class == required)
                    yield return usage;
        }
        if (launcher.LoadedAmmo != null && launcher.LoadedAmount > 0)
            foreach (var usage in launcher.LoadedAmmo.Usages)
                if (usage.Class == required)
                    yield return usage;
    }

    public static WeaponLoadout FromCurrent(Agent agent)
    {
        if (agent == null)
            throw new ArgumentNullException(nameof(agent));
        var equipment = agent.Equipment ?? throw new ArgumentException("Missing mission equipment.", nameof(agent));
        var weapons = new List<EquippedWeapon>();
        for (var slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumPrimaryWeaponSlots; slot++)
        {
            var current = equipment[slot];
            if (current.IsEmpty)
                continue;
            var ammo = current.Ammo > 0 && current.AmmoWeapon.Item != null
                ? WeaponInfo.From(current.AmmoWeapon.Item)
                : null;
            weapons.Add(new EquippedWeapon(slot, WeaponInfo.From(current.Item), current.Amount, ammo, current.Ammo));
        }
        return new WeaponLoadout(weapons);
    }
}

public sealed class EquipmentInfo : WeaponLoadout
{
    public MountInfo? Mount { get; }
    public bool HasMount => Mount != null;
    public bool HasHarness { get; }
    public ArmorValues BaseArmor { get; }
    public ArmorValues ModifiedArmor { get; }
    public IReadOnlyDictionary<EquipmentIndex, string> ItemIds { get; }

    public static EquipmentInfo From(Equipment equipment)
    {
        if (equipment == null)
            throw new ArgumentNullException(nameof(equipment));
        var weapons = new List<EquippedWeapon>();
        for (var slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumPrimaryWeaponSlots; slot++)
        {
            var item = equipment[slot].Item;
            if (item != null)
                weapons.Add(new EquippedWeapon(slot, WeaponInfo.From(item)));
        }
        return new EquipmentInfo(equipment, weapons);
    }

    private EquipmentInfo(Equipment equipment, List<EquippedWeapon> weapons) : base(weapons)
    {
        var ids = new Dictionary<EquipmentIndex, string>();
        for (int i = 0; i < (int)EquipmentIndex.NumEquipmentSetSlots; i++)
        {
            var slot = (EquipmentIndex)i;
            var element = equipment[slot];
            if (element.Item == null)
                continue;
            ids.Add(slot, element.Item.StringId);
            if (slot == EquipmentIndex.Horse && element.Item.HasHorseComponent)
                Mount = MountInfo.From(element.Item);
            if (slot == EquipmentIndex.HorseHarness)
                HasHarness = true;
            if (slot >= EquipmentIndex.Head && slot <= EquipmentIndex.Cape && element.Item.HasArmorComponent)
            {
                var armor = ArmorInfo.From(element);
                BaseArmor += armor.Base;
                ModifiedArmor += armor.Modified;
            }
        }
        ItemIds = new System.Collections.ObjectModel.ReadOnlyDictionary<EquipmentIndex, string>(ids);
    }
}
