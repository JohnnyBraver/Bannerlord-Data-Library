using System;
using TaleWorlds.Core;

namespace BannerlordDataLibrary;

[Flags]
public enum DamageKinds
{
    None = 0,
    Cut = 1,
    Pierce = 2,
    Blunt = 4
}

public readonly struct DamageSet
{
    public DamageKinds Types { get; }
    public bool IsComplete { get; }

    internal DamageSet(DamageKinds types, bool complete)
    {
        Types = types;
        IsComplete = complete;
    }

    public bool HasAny(DamageKinds kinds) => (Types & kinds) != 0;
    public bool IsOnly(DamageKinds kind) => IsComplete && kind != DamageKinds.None && Types == kind;

    internal DamageSet Add(DamageTypes type)
    {
        var kind = type switch
        {
            DamageTypes.Cut => DamageKinds.Cut,
            DamageTypes.Pierce => DamageKinds.Pierce,
            DamageTypes.Blunt => DamageKinds.Blunt,
            _ => DamageKinds.None
        };
        return new DamageSet(Types | kind, IsComplete && kind != DamageKinds.None);
    }

    internal DamageSet Incomplete() => new DamageSet(Types, false);

    public static DamageSet operator |(DamageSet left, DamageSet right) =>
        new DamageSet(left.Types | right.Types, left.IsComplete && right.IsComplete);
}
