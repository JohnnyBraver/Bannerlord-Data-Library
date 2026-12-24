using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordDataLibrary;

public enum IdentificationSource { None, Usage, ItemId }

public sealed class WeaponInfo
{
    public string Id { get; }
    public string Name { get; }
    public IReadOnlyList<WeaponUsage> Usages { get; }
    public WeaponUsage? PrimaryUsage { get; }
    public IdentificationSource JavelinSource { get; }
    public bool IsJavelin => JavelinSource != IdentificationSource.None;
    public bool HasThrownPolearmUsage { get; }

    public static WeaponInfo From(ItemObject item) =>
        new WeaponInfo(item ?? throw new ArgumentNullException(nameof(item)));

    private WeaponInfo(ItemObject item)
    {
        Id = item.StringId ?? string.Empty;
        Name = item.Name?.ToString() ?? string.Empty;
        var usages = new List<WeaponUsage>();
        if (item.Weapons != null)
        {
            foreach (var data in item.Weapons)
            {
                var usage = new WeaponUsage(data);
                usages.Add(usage);
                if (data == item.PrimaryWeapon)
                    PrimaryUsage = usage;
            }
        }
        Usages = usages.AsReadOnly();
        HasThrownPolearmUsage = usages.Any(u => u.Matches("TwoHandedPolearm_Thrown"));
        if (HasThrownPolearmUsage)
            return;
        if (usages.Any(u => u.Matches("Javelin") || u.Matches("OneHandedPolearm_JavelinAlternative")))
            JavelinSource = IdentificationSource.Usage;
        else if (Id.IndexOf("javelin", StringComparison.OrdinalIgnoreCase) >= 0)
            JavelinSource = IdentificationSource.ItemId;
    }
}

public sealed class WeaponUsage
{
    public WeaponClass Class { get; }
    public WeaponClass AmmoClass { get; }
    public string? Usage { get; }
    public WeaponFlags Flags { get; }
    public ItemObject.ItemUsageSetFlags UsageFlags { get; }
    public bool IsMelee { get; }
    public bool IsRanged { get; }
    public bool IsAmmo { get; }
    public bool IsShield { get; }
    public bool IsPolearm { get; }
    public bool IsOneHanded { get; }
    public bool IsTwoHanded { get; }
    public bool IsConsumable { get; }
    public int SwingDamage { get; }
    public int ThrustDamage { get; }
    public int MissileDamage { get; }
    public DamageTypes SwingDamageType { get; }
    public DamageTypes ThrustDamageType { get; }
    public int Length { get; }
    public int Handling { get; }
    public int Accuracy { get; }
    public int SwingSpeed { get; }
    public int ThrustSpeed { get; }
    public int MissileSpeed { get; }
    public int MaxDataValue { get; }
    public bool CanSwing => IsMelee && SwingDamage > 0;
    public bool CanThrust => IsMelee && ThrustDamage > 0;
    public bool IsLauncher => IsRanged && !IsAmmo && !IsConsumable && AmmoClass != WeaponClass.Undefined;
    public bool CanThrow => IsRanged && IsConsumable && !IsAmmo;
    public bool IsCouchable => PassivePolearm(ItemObject.ItemUsageSetFlags.RequiresMount);
    public bool IsBraceable => PassivePolearm(ItemObject.ItemUsageSetFlags.RequiresNoMount);

    private bool PassivePolearm(ItemObject.ItemUsageSetFlags stance)
    {
        var required = stance | ItemObject.ItemUsageSetFlags.PassiveUsage;
        return IsPolearm && (UsageFlags & required) == required;
    }

    internal bool Matches(string usage) => string.Equals(Usage, usage, StringComparison.OrdinalIgnoreCase);

    internal WeaponUsage(WeaponComponentData data)
    {
        Class = data.WeaponClass;
        AmmoClass = data.AmmoClass;
        Usage = data.ItemUsage;
        Flags = data.WeaponFlags;
        if (!string.IsNullOrEmpty(Usage))
            UsageFlags = MBItem.GetItemUsageSetFlags(Usage);
        IsMelee = data.IsMeleeWeapon;
        IsRanged = data.IsRangedWeapon;
        IsAmmo = data.IsAmmo;
        IsShield = data.IsShield;
        IsPolearm = data.IsPolearm;
        IsOneHanded = data.IsOneHanded;
        IsTwoHanded = data.IsTwoHanded;
        IsConsumable = data.IsConsumable;
        SwingDamage = data.SwingDamage;
        ThrustDamage = data.ThrustDamage;
        MissileDamage = data.MissileDamage;
        SwingDamageType = data.SwingDamageType;
        ThrustDamageType = data.ThrustDamageType;
        Length = data.WeaponLength;
        Handling = data.Handling;
        Accuracy = data.Accuracy;
        SwingSpeed = data.SwingSpeed;
        ThrustSpeed = data.ThrustSpeed;
        MissileSpeed = data.MissileSpeed;
        MaxDataValue = data.MaxDataValue;
    }
}
