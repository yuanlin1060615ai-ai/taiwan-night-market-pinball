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
    public const double SlotTop = 748;
    public const double BallRadius = 14;
    public const double PinRadius = 6;
    public const double BallStartX = 660;
    public const double BallStartY = 815;
    public const double TroughY = 890;
    public const int BallsPerSlotColumn = 4;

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
        const double centerX = (BoardLeft + DividerX) / 2;

        // 釘陣以主盤面中心對稱，避免舊版右側通道讓靠發射道的第一格
        // 進球率遠高於其他格子。
        for (var row = 0; row < 9; row++)
        {
            var y = 250 + row * 54;
            var offsets = row % 2 == 0
                ? new[] { 28d, 84d, 140d, 196d, 252d }
                : new[] { 0d, 56d, 112d, 168d, 224d, 280d };

            foreach (var offset in offsets)
            {
                pins.Add(new Pin(centerX - offset, y, row == 3 && offset == 28));
                if (offset > 0)
                {
                    pins.Add(new Pin(centerX + offset, y, false));
                }
            }
        }

        return pins;
    }

    public static (double X, double Y) GetSettledBallPosition(int slotIndex, int existingCountInSlot)
    {
        var slotCenterX = BoardLeft + (slotIndex + 0.5) * SlotWidth;
        var column = existingCountInSlot / BallsPerSlotColumn;
        var row = existingCountInSlot % BallsPerSlotColumn;
        var columnOffset = column switch
        {
            0 => 0,
            1 => -BallRadius * 2,
            _ => BallRadius * 2
        };

        // 一直欄直立四顆剛好填滿格子；第五顆起再往左右欄堆。
        return (
            slotCenterX + columnOffset,
            BoardBottom - BallRadius - row * BallRadius * 2);
    }

    // 球槽彈珠全部靠右排隊：index 0 是最靠近發射道的一顆。
    public static double GetTroughBallX(int index) =>
        DividerX - BallRadius - 14 - index * (BallRadius * 2 + 3);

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
