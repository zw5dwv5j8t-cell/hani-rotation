using HaniRotation;
using static HaniRotation.RedMagePvp;

internal static class PvpChecks
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok)
        {
            if (!ok) throw new System.Exception($"Red Mage PvP case {count+1}");
            count++;
        }
        Check(!new Configuration().RedMagePvpEnabled);
        var r = new RedMagePvp { Hp=60000,MaxHp=60000,Mp=10000,Combat=true,Stationary=true,Spell=Jolt };
        void Pick(RedMagePvp x,uint main,uint extra=0) => Check(x.Decide()==new Guidance(main,extra,0));
        Pick(r,Jolt);
        Pick(r with { Combat=false,Stationary=false },Jolt);
        Pick(r with { Combat=false,Stationary=false,CanSilence=true },Resolution);
        var far = r with { Combat=false,Stationary=false,Spell=0,DistantSpell=Jolt };
        Check(far.Decide()==new Guidance(0,0,Jolt));
        Pick(far with { EnemyGuard=true },0);
        Pick(far with { Controlled=true },0);
        Check(r.CastPreview(Jolt,0.75f,true,true).Primary==Impact);
        Check(r.CastPreview(Jolt,0.76f,true,true)==default);
        Check(r.CastPreview(Jolt,0.1f,false,true)==default);
        Check(r.CastPreview(Jolt,0.1f,true,false)==default);
        Check(r.CastPreview(Resolution,0.1f,true,true)==default);
        Check((r with { EnemyGuard=true }).CastPreview(Jolt,0.2f,true,true)==default);
        Check((r with { Controlled=true }).CastPreview(Jolt,0.2f,true,true)==default);
        Check(PreviewButton(Jolt,Impact)==Impact && PreviewButton(Impact,Impact)==Impact);
        Check(PreviewButton(Riposte,Impact)==Riposte);
        Check(PreviewGcd(Impact,57) && PreviewGcd(Scorch,57) && PreviewGcd(Prefulgence,57));
        Check(!PreviewGcd(Impact,3) && !PreviewGcd(Riposte,57) && !PreviewGcd(Guard,57));
        Pick(r with { Stationary=false },0);
        Pick(r with { Stationary=false,Spell=Impact },Impact);
        Pick(r with { CanSilence=true },Resolution);
        Pick(r with { Sword=Riposte,Buff=Embolden },Riposte,Embolden);
        Pick(r with { Buff=Prefulgence,Spell=Impact },Prefulgence);
        Pick(r with { Barrier=Thorns,Buff=Embolden },Jolt,Thorns);
        Pick(r with { CanCross=true,Finisher=true },Cross);
        Pick(r with { CanCross=true },Jolt);
        Pick(r with { Finisher=true },Jolt);
        Pick(r with { EnemyGuard=true,CanSilence=true },0);
        Pick(r with { EnemyGuard=true,Sword=Riposte },Riposte);
        Pick(r with { EnemyGuard=true,Sword=Scorch },0);
        Pick(r with { Hp=0 },0);
        Pick(r with { Spell=0,Buff=Embolden },0);
        var danger = r with { Hp=12000,CanGuard=true,CanHeal=true,CanCleanse=true,Barrier=Forte };
        Pick(danger,Guard);
        Pick(danger with { Controlled=true },Purify);
        Pick(danger with { Controlled=true,Mp=1999 },Guard);
        Pick(danger with { Protected=true,Controlled=true },0);
        Pick(danger with { Hp=44000,Spell=0,Mp=2000 },Recuperate);
        Pick(danger with { Hp=44001 },Jolt);
        Pick(danger with { Hp=30000,Mp=1000 },Forte);
        Pick(danger with { Combat=false,Spell=0 },Recuperate);
        foreach (var (a,b) in new[]{(Riposte,Zwerchhau),(Zwerchhau,Redoublement),(Redoublement,Scorch)})
        {
            Check(SwordStep(Riposte,a)==b && SwordStep(b,0)==b);
            Check(Display(0,0,b,true)==b);
            Pick(r with { Sword=b,Buff=Prefulgence,CanCross=true,Finisher=true },b);
        }
        Check(SwordStep(Riposte,0)==Riposte);
        Check(Display(Jolt,Impact,0,false)==Impact);
        Check(Display(Forte,Thorns,0,false)==Thorns);
        Check(Display(Embolden,Prefulgence,0,false)==Prefulgence);
        Check(Display(7503,Jolt,0,false)==0 && Display(Jolt,7503,0,false)==0);
        Check(Guarded(3054) && Guarded(3673) && !Guarded(1343));
        Check(Cleansable(3085) && !Cleansable(3054));
        Check(r.ExpectSpell(Jolt) && !(r with {Stationary=false}).ExpectSpell(Jolt));
        Check((r with {Stationary=false}).ExpectSpell(Impact));
        Check(!(r with {EnemyGuard=true}).ExpectSpell(Impact) && !(r with {Controlled=true}).ExpectSpell(Jolt));
        var blocked = new Failure(1,Cue.Primary,new(Jolt,Impact,Availability.Blocked,579,RangeResult:566));
        var pick = new Guidance(Impact,0,0);
        var ready = new Frame(pick,pick,new(Jolt,Impact,Availability.Ready),default,default,false);
        Check(ready.Missing(Cue.None).Reason==2 && ready.Missing(Cue.Primary)==default);
        using var gaps = new GapReports();
        GapReport Sample(Failure f,uint prev) => f.Report("0.8.0.10",JobId.RedMage,100,false,0,prev,8,0,8000,[]);
        void Tick(long time,bool pvp,Failure f) => gaps.Observe(time,JobId.RedMage,false,f,0,Sample,123,true,pvp);
        Tick(0,false,blocked);
        Tick(800,false,blocked);
        Tick(900,true,blocked);
        Tick(1700,true,blocked);
        Check(gaps.Pending==0);
        Tick(2400,true,blocked);
        Tick(2500,false,blocked);
        Check(gaps.Pending==1 && gaps.Last is {pvp:true,aoe:0,ms:1500,action:Jolt,adjusted:Impact,rangeResult:566});
        if (System.Environment.GetEnvironmentVariable("HANI_SYNTHETIC")=="1")
            System.Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(gaps.Last));
        Tick(3300,false,blocked);
        Tick(4000,false,blocked);
        Tick(4100,true,default);
        Check(gaps.Pending==2 && gaps.Last is {pvp:false,ms:1500});
        Check(!System.Text.Json.JsonSerializer.Serialize(gaps.Last).Contains("\"pvp\""));
        System.Console.WriteLine($"{count} Red Mage PvP checks passed.");
    }
}
