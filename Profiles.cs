using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordDataLibrary;

public sealed class SubModule : MBSubModuleBase { }

public sealed class CharacterInfo
{
    public string Id { get; }
    public string? CultureId { get; }
    public int Level { get; }
    public int? Tier { get; }
    public bool IsHero { get; }
    public bool IsMounted { get; }
    public FormationClass NativeFormationClass { get; }
    public IReadOnlyList<EquipmentInfo> BattleLoadouts { get; }

    public static CharacterInfo From(BasicCharacterObject character) =>
        new CharacterInfo(character ?? throw new ArgumentNullException(nameof(character)));

    private CharacterInfo(BasicCharacterObject character)
    {
        Id = character.StringId;
        CultureId = character.Culture?.StringId;
        Level = character.Level;
        Tier = (character as CharacterObject)?.Tier;
        IsHero = character.IsHero;
        IsMounted = character.IsMounted;
        NativeFormationClass = character.DefaultFormationClass;

        var variants = new List<EquipmentInfo>();
        if (character.BattleEquipments != null)
        {
            foreach (var kit in character.BattleEquipments)
                if (kit != null)
                    variants.Add(EquipmentInfo.From(kit));
        }
        if (variants.Count == 0 && character.Equipment is Equipment fallback)
            variants.Add(EquipmentInfo.From(fallback));
        BattleLoadouts = variants.AsReadOnly();
    }
}

public sealed class AgentInfo
{
    public CharacterInfo? Character { get; }
    public EquipmentInfo? SpawnEquipment { get; }
    public WeaponLoadout? CurrentEquipment { get; }
    public bool IsMounted { get; }
    public bool? HasAmmunition => CurrentEquipment?.HasCompatibleAmmo;

    public static AgentInfo From(Agent agent) =>
        new AgentInfo(agent ?? throw new ArgumentNullException(nameof(agent)));

    private AgentInfo(Agent agent)
    {
        if (agent.Character != null)
            Character = CharacterInfo.From(agent.Character);
        IsMounted = agent.HasMount;
        if (agent.SpawnEquipment != null)
            SpawnEquipment = EquipmentInfo.From(agent.SpawnEquipment);
        if (agent.Equipment != null)
            CurrentEquipment = WeaponLoadout.FromCurrent(agent);
    }
}

public sealed class MountInfo
{
    public string Id { get; }
    public string? MonsterId { get; }
    public int Speed { get; }
    public int Maneuver { get; }
    public int ChargeDamage { get; }
    public int HitPoints { get; }
    public bool IsRideable { get; }
    public bool IsPackAnimal { get; }

    public static MountInfo From(ItemObject item) =>
        new MountInfo(item ?? throw new ArgumentNullException(nameof(item)));

    private MountInfo(ItemObject item)
    {
        var mount = item.HorseComponent ?? throw new ArgumentException("Expected a mount item.", nameof(item));
        Id = item.StringId;
        MonsterId = mount.Monster?.StringId;
        Speed = mount.Speed;
        Maneuver = mount.Maneuver;
        ChargeDamage = mount.ChargeDamage;
        HitPoints = mount.HitPoints;
        IsRideable = mount.IsRideable;
        IsPackAnimal = mount.IsPackAnimal;
    }
}

public readonly struct ArmorValues
{
    public int Head { get; }
    public int Body { get; }
    public int Arms { get; }
    public int Legs { get; }
    public int Total => Head + Body + Arms + Legs;

    internal ArmorValues(int head, int body, int arms, int legs)
    {
        Head = head;
        Body = body;
        Arms = arms;
        Legs = legs;
    }

    public static ArmorValues operator +(ArmorValues a, ArmorValues b) =>
        new ArmorValues(a.Head + b.Head, a.Body + b.Body, a.Arms + b.Arms, a.Legs + b.Legs);
}

public sealed class ArmorInfo
{
    public ArmorValues Base { get; }
    public ArmorValues Modified { get; }

    public static ArmorInfo From(EquipmentElement element) => new ArmorInfo(element);

    private ArmorInfo(EquipmentElement element)
    {
        var armor = element.Item?.ArmorComponent ??
            throw new ArgumentException("Expected an armor item.", nameof(element));
        Base = new ArmorValues(armor.HeadArmor, armor.BodyArmor, armor.ArmArmor, armor.LegArmor);
        Modified = new ArmorValues(element.GetModifiedHeadArmor(), element.GetModifiedBodyArmor(),
            element.GetModifiedArmArmor(), element.GetModifiedLegArmor());
    }
}
