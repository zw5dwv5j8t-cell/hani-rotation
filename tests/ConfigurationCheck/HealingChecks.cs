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
            Healing.Choose(party, c, 1, level, lily, (action, target) =>
                action != blocked && (action is 124 or 16534 ? target == 1 : target != 0));
        void Expect(Heal actual, Heal expected)
        {
            if (actual != expected) throw new Exception($"Healing {actual} expected {expected}");
        }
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
        c.GroupMinimum = 2;
        Expect(Pick([tank, dps]), new(16534, 768, false));
        c.GroupHealing = false;
        Expect(Pick([tank, dps]), new(3570, 256, false));
        c.TankHp = 65;
        c.GroupMinimum = 99;
        c = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(c));
        if (c.GroupMinimum != 8 || c.GroupHealing) throw new Exception("Healing settings");
        Expect(Pick([tank]), default);
    }
}
