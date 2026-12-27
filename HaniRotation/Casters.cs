namespace HaniRotation;

internal enum Caster : uint { None, BlackMage = 25, Summoner = 27, RedMage = 35, Pictomancer = 42 }

internal static class Casters
{
    // A basic hostile spell for the target check. Unknown jobs never read a gauge.
    public static uint Probe(Caster job) => job switch
    {
        Caster.BlackMage => 142, Caster.Summoner => 163,
        Caster.RedMage => 7503, Caster.Pictomancer => 34650, _ => 0
    };

    public static string Name(Caster job) => job switch
    {
        Caster.BlackMage => "Black Mage", Caster.Summoner => "Summoner",
        Caster.RedMage => "Red Mage", Caster.Pictomancer => "Pictomancer",
        _ => "No supported caster active"
    };

    // Match upgraded and temporarily transformed actions to their hotbar buttons.
    public static uint Button(uint id) => id switch
    {
        153 or 36986 => 144, 7420 or 36987 => 7447,
        25794 => 147, 25795 => 25793, 25797 => 141,
        172 or 3579 or 25820 or 16514 or 36994 => 163,
        25826 or 25821 or 16515 or 36995 => 16511,
        3581 or 7427 or 25831 or 36992 => 25800,
        25805 or 25838 => 25802, 25806 or 25839 => 25803, 25807 or 25840 => 25804,
        >= 25808 and <= 25813 or >= 25817 and <= 25819 or >= 25823 and <= 25825 => 25883,
        >= 25814 and <= 25816 or >= 25827 and <= 25829 or >= 25832 and <= 25834 => 25884,
        3582 or 25830 or 25835 or 25836 or 25837 or 25885 or 36996 => 25822,
        16516 or 36998 => 7429, 36990 => 181,
        34651 or 34652 => 34650, 34654 or 34655 => 34653,
        34657 or 34658 => 34656, 34660 or 34661 => 34659,
        >= 34664 and <= 34667 => 34689, 34668 => 34690, 34669 => 34691,
        >= 34670 and <= 34673 => 35347, 34674 => 35348, 34675 => 35349,
        34677 => 34676, 34679 or 34680 => 34678,
        _ => Rotation.Button(id)
    };
}

internal readonly record struct BlackMage(int Level, bool Aoe, uint Mp, bool Fire, bool Ice, int Hearts)
{
    public bool Thunder { get; init; }
    public bool Paradox { get; init; }
    public bool Firestarter { get; init; }
    public bool Star { get; init; }
    public bool Polyglot { get; init; }
    public bool Manafont { get; init; }
    public bool Amplifier { get; init; }
    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 18;
        uint cold = Aoe && Level >= 12 ? 25793u : Level >= 35 ? 154u : 142u;
        uint hot = groups ? 147u : Level >= 35 ? 152u : 141u;
        uint ability = Fire && Mp < 800 && Level >= 30 && Manafont ? 158u :
            Level >= 86 && Amplifier && !Polyglot && (Fire || Ice) ? 25796u : 0;
        uint spell;
        if (Level >= 100 && Fire && Star) spell = 36989;
        else if (Thunder && Level >= 6) spell = groups && Level >= 26 ? 7447u : 144u;
        else if (Level >= 90 && Paradox && (Ice || Fire && Mp >= 1600) && !groups) spell = 141;
        else if (Level >= 70 && Polyglot) spell = groups || Level < 80 ? 7422u : 16507u;
        else if (Level < 2) spell = cold;
        else if (Ice)
        {
            if (groups && Level >= 40 && (Mp < 10000 || Level >= 58 && Hearts == 0)) spell = 159;
            else if (Level >= 58 && Hearts == 0) spell = 3576;
            else spell = Mp < 10000 ? cold : hot;
        }
        else if (!Fire) spell = Mp < 4000 ? cold : hot;
        else if (groups && Level >= 50 && Mp >= 800) spell = 162;
        else if (!groups && Level >= 42 && Firestarter) spell = 152;
        else if (Level is >= 4 and < 35 && Mp < (groups ? 4500 : 2400)) spell = 149;
        else if (Mp >= (groups ? 3000 : Hearts > 0 ? 800 : 1600))
            spell = groups ? 147u : Level >= 60 ? 3577u : 141u;
        else if (Level >= 72 && Mp >= 800) spell = 16505;
        else spell = cold;
        return new(spell, ability, 0);
    }
}

internal readonly record struct Summoner(int Level, bool Aoe)
{
    public bool Pet { get; init; }
    public bool Trance { get; init; }
    public bool Charge { get; init; }
    public bool Ruby { get; init; }
    public bool Topaz { get; init; }
    public bool Emerald { get; init; }
    public bool Attuned { get; init; }
    public bool Further { get; init; }
    public bool Stacks { get; init; }
    public bool Drain { get; init; }
    public bool Spend { get; init; }
    public bool Flash { get; init; }
    public bool Searing { get; init; }
    public bool Enkindle { get; init; }
    public bool FlowAbility { get; init; }
    public bool FlowSpell { get; init; }
    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 26;
        uint filler = groups ? 16511u : 163u;
        uint skill = Level >= 66 && Searing ? 25801u :
            Level >= 96 && Flash ? 36991u :
            Level >= 70 && Enkindle ? 7429u :
            Level >= 60 && FlowAbility ? 25822u :
            Level >= 10 && Stacks && Spend ? (groups && Level >= 40 ? 3578u : 181u) :
            Level >= 10 && !Stacks && Drain ? (groups && Level >= 52 ? 16510u : 16508u) : 0;
        uint spell;
        if (Trance && Level >= 6) spell = filler;
        else if (Level >= 86 && FlowSpell) spell = 25822;
        else if (Attuned && Level >= 6) spell = groups ? 25884u : 25883u;
        else if (!Pet && Level >= 2) return new(25798, 0, 0);
        else if (Level >= 6 && Charge) spell = 25800;
        else if (Level >= 15 && Topaz) spell = 25803;
        else if (Level >= 22 && Emerald) spell = 25804;
        else if (Level >= 6 && Ruby) spell = 25802;
        else if (Level >= 62 && Further) spell = 7426;
        else spell = filler;
        return new(spell, skill, 0);
    }
}

internal readonly record struct Pictomancer(int Level, bool Aoe)
{
    public bool Creature { get; init; }
    public bool Weapon { get; init; }
    public bool Landscape { get; init; }
    public bool Portrait { get; init; }
    public bool Living { get; init; }
    public bool Steel { get; init; }
    public bool Scenic { get; init; }
    public bool Hammer { get; init; }
    public bool Subtractive { get; init; }
    public bool Palette { get; init; }
    public bool BlackPaint { get; init; }
    public bool Paint { get; init; }
    public bool Rainbow { get; init; }
    public bool Prism { get; init; }
    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 25;
        uint skill = Level >= 70 && Landscape && Scenic ? 35349u :
            Level >= 30 && Portrait ? 34676u :
            Level >= 30 && Creature && Living ? 35347u :
            Level >= 50 && Weapon && Steel && !Hammer ? 35348u :
            Level >= 60 && Palette && !Subtractive ? 34683u : 0;
        uint spell = Level >= 100 && Prism ? 34681u :
            Level >= 92 && Rainbow ? 34688u :
            Level >= 50 && Hammer ? 34678u :
            Level >= 60 && Subtractive ? (groups ? 34659u : 34653u) :
            Level >= 90 && BlackPaint ? 34663u :
            Level >= 80 && Paint ? 34662u :
            Level >= 30 && !Creature ? 34689u :
            Level >= 50 && !Weapon ? 34690u :
            Level >= 70 && !Landscape ? 34691u :
            groups ? 34656u : 34650u;
        return new(spell, skill, 0);
    }
}
