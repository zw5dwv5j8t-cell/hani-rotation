using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaniRotation;

internal sealed class CombatState(IObjectTable objects, ITargetManager targets, IJobGauges gauges, IClientState client, IPlayerState player, IBuddyList buddies)
{
    public Caster Job => player.IsLoaded ? (Caster)(objects.LocalPlayer?.ClassJob.RowId ?? 0) : Caster.None;

    public unsafe Guidance Read(bool aoe)
    {
        var p = objects.LocalPlayer;
        var t = targets.Target;
        var job = Job;
        uint probe = Casters.Probe(job);
        if (probe == 0 || p == null || p.IsDead || client.IsPvP ||
            t == null || !t.IsTargetable || t.IsDead || t.Address == 0 || p.Address == 0) return default;
        var am = ActionManager.Instance();
        var enemy = (GameObject*)t.Address;
        if (am == null || !ActionManager.CanUseActionOnTarget(probe, enemy)) return default;
        int level = player.EffectiveLevel;
        bool combat = (p.StatusFlags & StatusFlags.InCombat) != 0;
        float Remaining(uint id) => am->IsRecastTimerActive(ActionType.Action, id)
            ? System.Math.Max(0, am->GetRecastTime(ActionType.Action, id) - am->GetRecastTimeElapsed(ActionType.Action, id)) : 0;
        if (job != Caster.RedMage)
        {
            bool weave = combat && !p.IsCasting && Remaining(am->GetAdjustedActionId(probe)) >= .55f;
            bool Ready(uint id) => am->GetActionStatus(ActionType.Action, am->GetAdjustedActionId(id)) == 0;
            bool Has(uint id)
            {
                foreach (var status in p.StatusList)
                    if (status.StatusId == id) return true;
                return false;
            }

            if (job == Caster.BlackMage)
            {
                var blm = gauges.Get<BLMGauge>();
                bool thunder = Has(3870);
                if (thunder && t is Dalamud.Game.ClientState.Objects.Types.IBattleChara target)
                    foreach (var dot in target.StatusList)
                        if (dot.SourceId == p.EntityId && (dot.StatusId is 161 or 162 or 163 or 1210 or 3871 or 3872) && dot.RemainingTime > 3)
                            thunder = false;
                return new BlackMage(level, aoe, p.CurrentMp, blm.InAstralFire, blm.InUmbralIce, blm.UmbralHearts)
                {
                    Thunder = thunder, Paradox = blm.IsParadoxActive, Firestarter = Has(165),
                    Star = blm.AstralSoulStacks >= 6, Polyglot = blm.PolyglotStacks > 0,
                    Manafont = combat && !p.IsCasting && Ready(158), Amplifier = weave && Ready(25796)
                }.Decide();
            }

            if (job == Caster.Summoner)
            {
                var smn = gauges.Get<SMNGauge>();
                uint flow = am->GetAdjustedActionId(25822);
                bool trance = am->GetAdjustedActionId(163) is 25820 or 16514 or 36994 ||
                    (level < 58 && Remaining(25800) > 0 && am->GetRecastTimeElapsed(ActionType.Action, 25800) < 15);
                return new Summoner(level, aoe)
                {
                    Trance = trance, Pet = buddies.PetBuddy != null || smn.SummonTimerRemaining > 0,
                    Charge = (combat || level >= 70) && Remaining(am->GetAdjustedActionId(25800)) == 0,
                    Ruby = smn.IsIfritReady, Topaz = smn.IsTitanReady, Emerald = smn.IsGarudaReady,
                    Attuned = smn.AttunementCount > 0, Further = Has(2701) || Has(1212) || Has(4399),
                    Stacks = smn.HasAetherflowStacks,
                    Drain = weave && Ready(aoe && level >= 52 ? 16510u : 16508u),
                    Spend = weave && Ready(aoe && level >= 40 ? 3578u : 181u),
                    Flash = weave && Has(3873) && Ready(36991),
                    Searing = weave && !Has(3873) && Ready(25801), Enkindle = weave && trance && Ready(7429),
                    FlowAbility = weave && (flow is 3582 or 36996 or 25836) && Ready(25822),
                    FlowSpell = flow is 25835 or 25837 or 25885
                }.Decide();
            }

            if (job != Caster.Pictomancer) return default;
            var pct = gauges.Get<PCTGauge>();
            return new Pictomancer(level, aoe)
            {
                Creature = pct.CreatureMotifDrawn, Weapon = pct.WeaponMotifDrawn, Landscape = pct.LandscapeMotifDrawn,
                Portrait = weave && (pct.MooglePortraitReady || pct.MadeenPortraitReady) && Ready(34676),
                Living = weave && Ready(35347), Steel = weave && Ready(35348), Scenic = weave && Ready(35349),
                Hammer = Has(3680), Subtractive = Has(3674),
                Palette = weave && (pct.PalleteGauge >= 50 || Has(3690)) && Ready(34683),
                BlackPaint = pct.Paint > 0 && Has(3691),
                Paint = pct.Paint > 0 && (pct.Paint >= 5 || level < 90),
                Rainbow = Has(3679), Prism = Has(3681)
            }.Decide();
        }

        var g = gauges.Get<RDMGauge>();
        bool instant = false, accel = false, buff = false, sword = false;
        float fire = 0, stone = 0, vice = 0, pre = 0, grand = 0;
        foreach (var s in p.StatusList)
        {
            switch (s.StatusId)
            {
                case 1249 or 167: instant = true; break;
                case 1238: accel = true; break;
                case 1234: fire = s.RemainingTime; break;
                case 1235: stone = s.RemainingTime; break;
                case 3875: sword = true; break;
                case 1239: buff = true; break;
                case 3876: vice = s.RemainingTime; break;
                case 3878: pre = s.RemainingTime; break;
                case 3877: grand = s.RemainingTime; break;
            }
        }
        var state = new Rotation(level, g.BlackMana, g.WhiteMana, instant, fire > 0, stone > 0,
            ActionManager.GetActionInRangeOrLoS(7504, (GameObject*)p.Address, enemy) == 0,
            sword, am->Combo.Timer > 0 ? am->Combo.Action : 0,
            am->GetAdjustedActionId(7503), am->GetAdjustedActionId(7505), am->GetAdjustedActionId(7507),
            level >= 45 && Remaining(7517) == 0, level >= 56 && Remaining(7519) == 0)
        {
            Aoe = aoe, MoulinetRange = level >= 52 && ActionManager.GetActionInRangeOrLoS(7513, (GameObject*)p.Address, enemy) == 0,
            Combat = combat, Pull = !combat && !p.IsCasting,
            Weave = !p.IsCasting && Remaining(7503) >= 0.65f,
            Buffed = buff, Accelerated = accel, FireTime = fire, StoneTime = stone,
            Vice = vice, Prefulgence = pre, GrandTime = grand,
            Swift = level >= 18 && Remaining(7561) == 0,
            Engagement = level >= 40 && am->GetCurrentCharges(16527) > 0,
            Charges = level >= 50 ? (int)am->GetCurrentCharges(7518) : 0,
            EmboldenIn = level >= 58 ? Remaining(7520) : float.PositiveInfinity,
            ManaficationIn = level >= 60 ? Remaining(7521) : float.PositiveInfinity
        };
        return (p.IsCasting ? state.Preview(p.CastActionId) : state).Decide();
    }
}
