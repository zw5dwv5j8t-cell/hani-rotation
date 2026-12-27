namespace HaniRotation;

internal enum JobId : uint { None, Bard = 23, Machinist = 31, Dancer = 38, BlackMage = 25, Summoner = 27, RedMage = 35, Pictomancer = 42 }

internal static class Jobs
{
    // A basic hostile action for the target check. Unknown jobs never read a gauge.
    public static uint Probe(JobId job) => job switch
    {
        JobId.Bard => 97, JobId.Machinist => 2866, JobId.Dancer => 15989,
        JobId.BlackMage => 142, JobId.Summoner => 163,
        JobId.RedMage => 7503, JobId.Pictomancer => 34650, _ => 0
    };

    public static string Name(JobId job) => job switch
    {
        JobId.Bard => "Bard", JobId.Machinist => "Machinist", JobId.Dancer => "Dancer",
        JobId.BlackMage => "Black Mage", JobId.Summoner => "Summoner",
        JobId.RedMage => "Red Mage", JobId.Pictomancer => "Pictomancer",
        _ => "No supported job active"
    };

    // Match upgraded and temporarily transformed actions to their hotbar buttons.
    public static uint Button(uint id) => id switch
    {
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
