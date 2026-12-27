namespace HaniRotation;

internal enum JobId : uint { None, WhiteMage = 24, Scholar = 28, Astrologian = 33, Sage = 40, Paladin = 19, Warrior = 21, DarkKnight = 32, Gunbreaker = 37, Viper = 41, Reaper = 39, Samurai = 34, Ninja = 30, Dragoon = 22, Monk = 20, Bard = 23, Machinist = 31, Dancer = 38, BlackMage = 25, Summoner = 27, RedMage = 35, Pictomancer = 42 }

internal static class Jobs
{
    // A basic hostile action for the target check. Unknown jobs never read a gauge.
    public static uint Probe(JobId job) => job switch
    {
        JobId.WhiteMage => 119, JobId.Scholar => 17869, JobId.Astrologian => 3596, JobId.Sage => 24283,
        JobId.Paladin => 9, JobId.Warrior => 31, JobId.DarkKnight => 3617, JobId.Gunbreaker => 16137,
        JobId.Monk => 53,
        JobId.Dragoon => 75,
        JobId.Ninja => 2240,
        JobId.Samurai => 7477,
        JobId.Reaper => 24373,
        JobId.Viper => 34606,
        JobId.Bard => 97, JobId.Machinist => 2866, JobId.Dancer => 15989,
        JobId.BlackMage => 142, JobId.Summoner => 163,
        JobId.RedMage => 7503, JobId.Pictomancer => 34650, _ => 0
    };

    public static string Name(JobId job) => job switch
    {
        JobId.WhiteMage => "White Mage", JobId.Scholar => "Scholar",
        JobId.Astrologian => "Astrologian", JobId.Sage => "Sage",
        JobId.Paladin => "Paladin", JobId.Warrior => "Warrior",
        JobId.DarkKnight => "Dark Knight", JobId.Gunbreaker => "Gunbreaker",
        JobId.Monk => "Monk",
        JobId.Dragoon => "Dragoon",
        JobId.Ninja => "Ninja",
        JobId.Samurai => "Samurai",
        JobId.Reaper => "Reaper",
        JobId.Viper => "Viper",
        JobId.Bard => "Bard", JobId.Machinist => "Machinist", JobId.Dancer => "Dancer",
        JobId.BlackMage => "Black Mage", JobId.Summoner => "Summoner",
        JobId.RedMage => "Red Mage", JobId.Pictomancer => "Pictomancer",
        _ => "No supported job active"
    };

    // Combo history uses parent IDs, but a separate follow-up key must match
    // the action currently displayed on that slot, in either replacement mode.
    public static uint DisplayButton(uint adjusted) => adjusted switch
    {
        36922 or 37005 or 37007 => adjusted,
        _ => Button(adjusted)
    };

    // A distant primary moves to Approach. A separate orange cue can also coexist with a main.
    public static bool NeedsAdjustment(uint button, Guidance guide) =>
        Replacement(button, guide) ||
        (guide.Approach != 0 && Replacement(button, guide with { Primary = guide.Approach }));

    private static bool Replacement(uint button, Guidance guide) =>
        button is 7383 or 7520 or 7521 || IsFollowUp(button, guide) ||
            (guide.Primary == 37009 && button == 136) || (guide.Secondary == 37012 && button == 7436) ||
            (guide.Secondary == 37029 && button == 16552) ||
            (guide.Primary == 3538 && button == 20) || (guide.Primary == 16153 && button == 16138) ||
            (guide.Primary == 36932 && button == 16472) || (guide.Primary == 36937 && button == 16164) ||
            (guide.Primary == 36952 && button is 3554 or 3556) ||
            (guide.Primary is >= 34627 and <= 34630 && button is 34606 or 34607 or 34614 or 34615 or 34621 or 34622 or 34624 or 34625) ||
            (guide.Secondary == 7399 && button == 92) || (guide.Secondary == 7400 && button == 3555) ||
            (guide.Primary == 25774 && button == 16493) || (guide.Secondary == 36969 && button == 24394) ||
            (guide.Primary is >= 15999 and <= 16002 && button is >= 15989 and <= 15996) ||
            (button == 107 && guide.Primary == 36976) || (button == 25785 && guide.Primary == 36977) ||
            (button == 3559 && guide.Secondary == 7404) || (button == 7414 && guide.Primary == 36982) ||
            (button == 16011 && guide.Primary == 25792) || (button == 15997 && guide.Primary == 36983) ||
            (button == 34662 && guide.Primary == 34663) || (button == 25801 && guide.Secondary == 36991) ||
            (button == 142 && guide.Primary == 141);

    public static bool RedMagePair(uint requested, uint button) => requested switch
    {
        7505 or 16524 => button is 7505 or 16524,
        7507 or 16525 => button is 7507 or 16525,
        7503 or 7509 => button is 7503 or 7509,
        _ => false
    };

    // Only the actual finisher is interchangeable, never the ordinary ST and AoE spells.
    public static uint RedMageDisplay(uint requested, uint expected, uint button, uint adjusted)
    {
        if (!RedMagePair(requested, button)) return button;
        bool finisher = expected switch
        {
            7525 => requested is 7505 or 16524,
            7526 => requested is 7507 or 16525,
            16530 or 25858 => requested is 7503 or 7509,
            _ => false
        };
        return finisher ? (adjusted == expected ? requested : 0) : button;
    }

    public static bool IsFollowUp(uint parent, Guidance guide) => parent switch
    {
        25766 => guide.Primary == 36949,
        7395 => guide.Primary == 36950,
        96 => guide.Secondary == 36953,
        16480 => guide.Secondary == 36956,
        16482 => guide.Secondary == 36964,
        _ => false
    };

    // Damaging point-blank actions only. Party buffs and dance steps have no proximity requirement.
    public static int Radius(uint action) => action switch
    {
        139 or 25860 or 7488 or 16485 or 36965 or 36967 => 8,
        16003 or 16004 or >= 16191 and <= 16196 or 25790 or 36984 => 15,
        3571 or 7444 => 20,
        23 or 41 or 51 or 62 or 70 or 2254 or 3545 or 3550 or 3621 or 3639 or 7381 or 7391 or
        7484 or 7485 or 7491 or >= 15993 and <= 15996 or 16008 or 16141 or 16149 or 16159 or
        16163 or 16457 or 16458 or 16462 or 16463 or 16468 or 16473 or 16488 or 16539 or
        24297 or 24315 or 24376 or 24377 or 24379 or 24381 or 25752 or 25760 or 25767 or
        25768 or 25780 or 25866 or 25882 or >= 34614 and <= 34619 or >= 34623 and <= 34626 or
        34635 or 34638 or 34639 or 36924 or 36931 or 36936 or 36948 or 37032 => 5,
        _ => 0
    };

    // Match upgraded and temporarily transformed actions to their hotbar buttons.
    public static uint Button(uint id) => id switch
    {
        127 or 3568 or 7431 or 16533 or 25859 => 119, 132 or 16532 => 121, 25860 => 139,
        3584 or 7435 or 16541 or 25865 => 17869, 17865 or 16540 => 17864, 25866 => 16539,
        3598 or 7442 or 16555 or 25871 => 3596, 3608 or 16554 => 3599, 25872 => 3615, 7444 => 37022,
        37010 => 133, 37030 => 3601, 24302 => 24288,
        37013 => 186, 24291 => 24284, 24292 or 37034 => 24286,
        24306 or 24312 or 24293 or 24308 or 24314 => 24283, 24307 or 24313 => 24289,
        24315 or 37032 => 24297, 24316 => 24304,
        3539 => 21, 25747 => 29, 36921 or 36922 => 7383,
        36918 or 36919 => 16460, 25748 or 25749 or 25750 => 16459,
        3549 or 16465 => 49, 3550 or 16463 => 51, 7389 or 36924 => 38, 36925 => 25753,
        16469 => 16466, 16470 => 16467, 7390 => 3625, 25755 => 3639,
        36928 or 36929 or 36930 => 7392, 36931 => 7391,
        16147 or 16150 => 16146, 16165 => 16144, 36938 or 36939 => 36937,
        16156 or 16157 or 16158 or 25759 or 36936 => 16155,
        36945 => 53, 36946 => 54, 36947 => 56, 25767 => 62,
        36942 or 25761 or 3547 => 36940, 36943 or 25763 or 16474 => 36941,
        3543 or 3545 or 25765 or 25768 or 25769 or 25882 or 36948 => 25764,
        16479 => 75, 36954 => 78, 36955 => 87, 25771 => 84, 25772 => 88,
        25770 => 86, 16478 => 92, 36957 => 2248, 3566 => 2246,
        36959 => 7401, 36960 => 7402, 36958 => 2258,
        36963 => 7477, 25780 => 7483, 7487 or 7488 or 7489 or 36965 or 36966 => 7867,
        25782 => 25781, 16485 or 16486 or 36967 or 36968 => 16483,
        24395 or 36970 => 24382, 24396 or 36971 => 24383, 24397 or 36972 => 24384,
        24390 or 24391 or 24399 => 24389, 24400 => 24392, 36973 => 24398,
        34608 or 34610 or 34612 => 34606, 34609 or 34611 or 34613 => 34607,
        34616 or 34618 => 34614, 34617 or 34619 => 34615, 34631 => 34626,
        34634 or 34635 or >= 34640 and <= 34643 => 35920,
        34636 or 34638 or 34644 => 35921, 34637 or 34639 or 34645 => 35922,
        16495 => 97, 7409 => 98, 7406 => 100, 7407 => 113, 25783 => 106,
        16494 => 36974, 36975 => 110, 25784 => 16496,
        7411 => 2866, 7412 => 2868, 7413 => 2873, 25786 => 2870,
        16500 => 2872, 16501 => 2864, 36978 => 7410, 36979 => 2874,
        36980 => 2890, 36981 => 25788,
        16003 or 16191 or 16192 or 36984 => 15997,
        16004 or >= 16193 and <= 16196 or 25790 => 15998, 36985 => 16005,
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
