namespace TaiwanNightMarketPinball.Game;

public static class BoardLayout
{
    public const double Width = 720;
    public const double Height = 920;
    public const double BoardLeft = 40;
    public const double BoardRight = 690;
    public const double BoardTop = 110;
    public const double BoardBottom = 860;
    public const double DividerX = 630;
    public const double DividerTop = 230;
    public const double SlotTop = 760;
    public const double BallRadius = 14;
    public const double PinRadius = 6;
    public const double BallStartX = 660;
    public const double BallStartY = 815;

    public static IReadOnlyList<Slot> Slots { get; } = new[]
    {
        new Slot(10, "拾分"),
        new Slot(20, "廿分"),
        new Slot(30, "卅分"),
        new Slot(60, "大獎"),
        new Slot(30, "卅分"),
        new Slot(20, "廿分"),
        new Slot(10, "拾分")
    };

    public static double SlotWidth => (DividerX - BoardLeft) / Slots.Count;

    public static IReadOnlyList<Pin> CreatePins()
    {
        var pins = new List<Pin>();

        for (var row = 0; row < 9; row++)
        {
            var y = 250 + row * 54;
            var startX = row % 2 == 0 ? 96 : 124;

            for (var x = startX; x <= 590; x += 56)
            {
                var isBonus = row == 3 && Math.Abs(x - 348) < 30;
                pins.Add(new Pin(x, y, isBonus));
            }
        }

        return pins;
    }

    public static int GetSlotIndex(double ballX)
    {
        var index = (int)((ballX - BoardLeft) / SlotWidth);
        return Math.Clamp(index, 0, Slots.Count - 1);
    }

    public static string GetPrizeName(int score) => score switch
    {
        >= 3000 => "大獎",
        >= 1800 => "中獎",
        >= 900 => "小獎",
        _ => "安慰獎"
    };
}

public sealed record Pin(double X, double Y, bool IsBonus);

public sealed record Slot(int Points, string Label);
