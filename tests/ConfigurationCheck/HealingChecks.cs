using System;
using HaniRotation;
using Newtonsoft.Json;

internal static class HealingChecks
{
    public static void Run()
    {
        // Sastasha screenshot: the 66px gauge is taller than the 56px row.
        foreach (float scale in new[] { .7f, 1f, 1.5f })
        {
            var box = HighlightBounds.PartyRow(new System.Numerics.Vector2(76, 384) * scale, 134 * scale, 82 * scale, 316 * scale, 56 * scale);
            for (int layer = 0; layer < HighlightBounds.Layers; layer++)
                if (!HighlightBounds.TryFit(box.Min, box.Max - box.Min, layer, out var line, 100, 5) ||
                    line.Min.Y <= 384 * scale || line.Max.Y >= 440 * scale || line.Max.X <= 316 * scale)
                    throw new Exception("Party outline escaped its row or cut off the name");
        }
        var c = JsonConvert.DeserializeObject<Configuration>("{}");
        if (c.HealingEnabled || !c.GroupHealing || !c.PartyHighlights) throw new Exception("Healing defaults");
        Patient tank = new(2, 8, 70, true, 6), dps = new(3, 9, 65, false, 20), self = new(1, 0, 60, false, 0);
        Heal Pick(Patient[] party, int level = 100, bool lily = true, uint blocked = 0) =>
            Healing.Choose(party, c, 1, JobId.WhiteMage, level, lily, (action, target) =>
                action != blocked && (action is 124 or 16534 ? target == 1 : target != 0));
        void Expect(Heal actual, Heal expected)
        {
            if (actual != expected) throw new Exception($"Healing {actual} expected {expected}");
        }
        var afflicted = self with { Hp = 100, Dispellable = true };
        foreach (var job in new[] { JobId.WhiteMage, JobId.Scholar, JobId.Astrologian, JobId.Sage })
            if (Healing.CleanseTarget([afflicted], job, 10, (a, t) => a == 7568 && t == 1) != (1u, 0))
                throw new Exception("Full HP Esuna");
        var urgent = dps with { Hp = 20, Dispellable = true };
        if (Healing.CleanseTarget([afflicted], JobId.WhiteMage, 9, (_, _) => true) != (0u, 0) ||
            Healing.CleanseTarget([self, afflicted with { Hp = 0 }, afflicted with { Distance = 31 }],
                JobId.Sage, 100, (_, _) => true) != (0u, 0) ||
            Healing.CleanseTarget([afflicted, urgent], JobId.Sage, 100, (_, _) => true) != (3u, 1) ||
            Healing.CleanseTarget([urgent, afflicted], JobId.Sage, 100, (_, id) => id == 1) != (1u, 0) ||
            Jobs.Button(7568) != Healing.Esuna) throw new Exception("Esuna eligibility, priority or button");
        var second = tank with { Dispellable = true };
        (uint, int) Queue(params Patient[] members) =>
            Healing.CleanseTarget(members, JobId.WhiteMage, 100, (_, _) => true);
        if (Queue(afflicted, urgent, second) != (3u, 2) ||
            Queue(afflicted, dps, second) != (2u, 1) ||
            Queue(afflicted, dps, tank) != (1u, 0) || Queue(self, dps, tank) != (0u, 0) ||
            new EsunaNotice(3, "Alice", 2).Label != "Esuna needed — Alice (+2 more)" ||
            new EsunaNotice(2, "Bob", 1).Label != "Esuna needed — Bob (+1 more)" ||
            new EsunaNotice(1, "Charlie", 0).Label != "Esuna needed — Charlie")
            throw new Exception("Esuna count and target progression");
        Expect(Pick([afflicted]), default);
        Expect(Pick([afflicted, tank]), new(3570, 256, false));
        Expect(Pick([afflicted, urgent]), new(140, 512, true));
        if (!c.EsunaLocked) throw new Exception("Esuna defaults to locked");
        c.EsunaLocked = false;
        c.EsunaPosition = new(.23f, .81f);
        var saved = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(c));
        if (saved.EsunaLocked || !saved.EsunaEnabled || saved.EsunaPosition != c.EsunaPosition) throw new Exception("Esuna position");
        Expect(Pick([dps]), default);
        Expect(Pick([tank]), new(3570, 256, false));
        Expect(Pick([tank], 52), new(16531, 256, false));
        Expect(Pick([tank], 52, false), new(135, 256, false));
        Expect(Pick([tank], 20), new(120, 256, false));
        Expect(Pick([tank], 20, false, 120), default);
        Expect(Pick([tank, self, dps]), new(16534, 769, false));
        Expect(Pick([tank, self, dps], blocked: 16534), new(124, 769, false));
        Expect(Pick([tank, self, dps], 15), new(124, 769, false));
        Expect(Pick([tank, self, dps with { Distance = 21 }]), new(3570, 1, false));
        Expect(Pick([tank, self, dps with { Hp = 30 }]), new(140, 512, true));
        Expect(Pick([tank, self, dps with { Hp = 30 }], blocked: 140), new(3570, 512, true));
        Expect(Pick([tank with { Hp = 0 }, dps with { Hp = 10, Distance = 31 }]), default);
        void Check(JobId job, int level, bool resource, uint single, uint group, uint blocked = 0)
        {
            bool Ready(uint action, uint target) => action != blocked &&
                (action is 186 or 3583 or 3600 or 16553 or 24299 or 24286 ? target == 1 : target is 1 or 2);
            Heal Run(Patient[] party) => Healing.Choose(party, c, 1, job, level, resource, Ready);
            Expect(Run([tank]), single == 0 ? default : new(single, 256, false));
            Expect(Run([tank, self, dps]), group != 0 ? new(group, 769, false) : single == 0 ? default : new(single, 1, false));
            Expect(Run([tank with { Hp = 20 }, self, dps]), single == 0 ? default : new(single, 256, true));
        }
        Check(JobId.Scholar, 100, true, 189, 3583);
        Check(JobId.Scholar, 100, false, 185, 186);
        Check(JobId.Scholar, 100, true, 189, 186, 3583);
        Check(JobId.Scholar, 18, false, 190, 0);
        Check(JobId.Astrologian, 100, false, 3614, 16553);
        Check(JobId.Astrologian, 100, false, 3610, 16553, 3614);
        Check(JobId.Astrologian, 100, false, 3614, 3600, 16553);
        Check(JobId.Astrologian, 10, false, 3594, 3600);
        Check(JobId.Sage, 100, true, 24303, 24299);
        Check(JobId.Sage, 100, true, 24296, 24299, 24303);
        Check(JobId.Sage, 100, false, 24284, 24286);
        Check(JobId.Sage, 18, true, 24284, 24286);
        Check(JobId.Paladin, 100, true, 0, 0);
        if (Jobs.Button(37013) != 186 || Jobs.Button(24291) != 24284 ||
            Jobs.Button(24292) != 24286 || Jobs.Button(37034) != 24286)
            throw new Exception("Healing button upgrades");
        c.GroupMinimum = 2;
        Expect(Pick([tank, dps]), new(16534, 768, false));
        c.GroupHealing = false;
        Expect(Pick([tank, dps]), new(3570, 256, false));
        c.TankHp = 65;
        c.GroupMinimum = 99;
        c = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(c));
        if (c.GroupMinimum != 8 || c.GroupHealing) throw new Exception("Healing settings");
        Expect(Pick([tank]), new(137, 256, false, true));
        c.Regeneration = c.Shields = false;
        Expect(Pick([tank]), default);

        c = new Configuration();
        var t = tank with { Hp = 80, FairyDistance = 5 };
        Patient[] group = [t, self with { Hp = 80, FairyDistance = 10 }, dps with { Hp = 80, FairyDistance = 20 }];
        Heal Prevent(JobId job, Patient[] party, bool primed = false) =>
            Healing.Choose(party, c, 1, job, 100, false, (_, _) => true, primed);
        Expect(Pick([t], 34), default);
        Expect(Pick([t with { Regen = true }]), new(7432, 256, false, true));
        Expect(Pick([t with { Regen = true, Shield = true }]), default);
        Expect(Prevent(JobId.Astrologian, [t]), new(3595, 256, false, true));
        Expect(Prevent(JobId.Astrologian, [t with { Regen = true }]), new(16556, 256, false, true));
        Expect(Prevent(JobId.Scholar, [t]), new(185, 256, false, true));
        Expect(Prevent(JobId.Sage, [t]), new(24290, 256, false, true));
        Expect(Prevent(JobId.Sage, [t], true), new(24284, 256, false, true));
        Expect(Pick(group), new(133, 769, false, true));
        Expect(Prevent(JobId.Astrologian, group), new(3601, 769, false, true));
        Expect(Prevent(JobId.Sage, group), new(24288, 769, false, true));
        Expect(Prevent(JobId.Scholar, group), new(16537, 769, false, true));
        group[0] = t with { FairyDistance = 21 };
        Expect(Prevent(JobId.Scholar, group), new(186, 769, false, true));
        c.Regeneration = false;
        Expect(Prevent(JobId.Sage, group), new(24290, 769, false, true));
        Expect(Prevent(JobId.Sage, group, true), new(24286, 769, false, true));
        c.PreventiveColor = new(.4f, .5f, .6f, 1);
        c.RefreshSeconds = 6;
        c = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(c));
        if (c.RefreshSeconds != 6 || c.Regeneration ||
            Prevent(JobId.Sage, group).Color(c) != new System.Numerics.Vector4(.4f, .5f, .6f, 1) ||
            Pick([tank]).Color(c) != Configuration.DefaultHealing ||
            Pick([tank with { Hp = 20 }]).Color(c) != Configuration.DefaultEmergency)
            throw new Exception("Healing colors or prevention settings");
    }
}
