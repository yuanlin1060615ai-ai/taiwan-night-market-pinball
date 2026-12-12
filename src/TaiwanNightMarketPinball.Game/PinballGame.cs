namespace TaiwanNightMarketPinball.Game;

public enum GamePhase
{
    Ready,
    Charging,
    BallInPlay,
    RoundComplete,
    GameOver
}

public sealed class PinballGame
{
    public const int BallsPerRound = 12;
    public const int TotalRounds = 3;
    public const int SameSlotBonusEvery = 4;
    public const int SameSlotBonusMultiplier = 10;

    private const double Gravity = 800;
    private readonly Random _random;
    private readonly HashSet<Pin> _hitBonusPins = new();
    private double _chargeDirection = 1;
    private double _stuckSeconds;
    private bool _enteredMainBoard;
    private readonly int[] _slotCounts = new int[BoardLayout.Slots.Count];

    public PinballGame(int seed = 20261211)
    {
        _random = new Random(seed);
        Pins = BoardLayout.CreatePins();
        StartNewGame();
    }

    public IReadOnlyList<Pin> Pins { get; }
    public GamePhase Phase { get; private set; }
    public int Round { get; private set; } = 1;
    public int BallsRemaining { get; private set; }
    public int Score { get; private set; }
    public int RoundScore { get; private set; }
    public IReadOnlyList<int> SlotCounts => _slotCounts;
    public int LastBonusPoints { get; private set; }
    public double Power { get; private set; }
    public double BallX { get; private set; } = BoardLayout.BallStartX;
    public double BallY { get; private set; } = BoardLayout.BallStartY;
    public double VelocityX { get; private set; }
    public double VelocityY { get; private set; }
    public Slot? LastSlot { get; private set; }
    public string Message { get; private set; } = "按住蓄力，放開射出彈珠！";
    public string PrizeName => BoardLayout.GetPrizeName(Score);

    public void StartNewGame()
    {
        Round = 1;
        Score = 0;
        StartRound();
        Message = "第一局開始，按住蓄力，放開射出彈珠！";
    }

    public bool StartNextRound()
    {
        if (Phase != GamePhase.RoundComplete || Round >= TotalRounds)
        {
            return false;
        }

        Round++;
        StartRound();
        Message = $"第 {Round} 局開始，固定 {BallsPerRound} 顆彈珠！";
        return true;
    }

    private void StartRound()
    {
        BallsRemaining = BallsPerRound;
        RoundScore = 0;
        Power = 0;
        LastSlot = null;
        LastBonusPoints = 0;
        Array.Clear(_slotCounts);
        ResetBall();
        Phase = GamePhase.Ready;
    }

    public bool BeginCharge()
    {
        if (Phase != GamePhase.Ready || BallsRemaining <= 0)
        {
            return false;
        }

        // 從可進盤面的力道起跳，避免短按時彈珠完全上不去。
        Power = 25;
        _chargeDirection = 1;
        Phase = GamePhase.Charging;
        Message = "蓄力中，放開就射出！";
        return true;
    }

    public void UpdateCharge(double deltaSeconds)
    {
        if (Phase != GamePhase.Charging || deltaSeconds <= 0)
        {
            return;
        }

        Power += _chargeDirection * 45 * deltaSeconds;

        if (Power >= 100)
        {
            Power = 100;
            _chargeDirection = -1;
        }
        else if (Power <= 25)
        {
            Power = 25;
            _chargeDirection = 1;
        }
    }

    public bool ReleaseLaunch()
    {
        if (Phase != GamePhase.Charging)
        {
            return false;
        }

        return LaunchWithPower(Power);
    }

    public bool LaunchWithPower(double power)
    {
        if (Phase is GamePhase.BallInPlay or GamePhase.RoundComplete or GamePhase.GameOver ||
            BallsRemaining <= 0)
        {
            return false;
        }

        Power = Math.Clamp(power, 0, 100);
        BallsRemaining--;
        BallX = BoardLayout.BallStartX;
        BallY = BoardLayout.BallStartY;
        VelocityX = 0;
        VelocityY = -(950 + Power * 5.5);
        _enteredMainBoard = false;
        _stuckSeconds = 0;
        _hitBonusPins.Clear();
        LastSlot = null;
        LastBonusPoints = 0;
        Phase = GamePhase.BallInPlay;
        Message = "彈珠出發！";
        return true;
    }

    public void Update(double deltaSeconds)
    {
        if (Phase == GamePhase.Charging)
        {
            UpdateCharge(deltaSeconds);
            return;
        }

        if (Phase != GamePhase.BallInPlay || deltaSeconds <= 0)
        {
            return;
        }

        var steps = Math.Max(1, (int)Math.Ceiling(deltaSeconds / (1d / 240d)));
        var step = deltaSeconds / steps;

        for (var i = 0; i < steps && Phase == GamePhase.BallInPlay; i++)
        {
            UpdatePhysics(step);
        }
    }

    public bool SimulateUntilSettled(double maxSeconds = 30)
    {
        var elapsed = 0d;
        const double step = 1d / 240d;

        while (Phase == GamePhase.BallInPlay && elapsed < maxSeconds)
        {
            Update(step);
            elapsed += step;
        }

        return Phase != GamePhase.BallInPlay;
    }

    /// <summary>
    /// 直接結算一顆落入指定格子的彈珠。遊戲物理結算與整合測試共用此規則。
    /// </summary>
    public Slot SettleBallInSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= BoardLayout.Slots.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex));
        }

        var slot = BoardLayout.Slots[slotIndex];
        LastSlot = slot;
        _slotCounts[slotIndex]++;

        var earnedPoints = slot.Points;
        LastBonusPoints = _slotCounts[slotIndex] % SameSlotBonusEvery == 0
            ? slot.Points * SameSlotBonusMultiplier
            : 0;
        earnedPoints += LastBonusPoints;

        Score += earnedPoints;
        RoundScore += earnedPoints;

        Message = LastBonusPoints > 0
            ? $"同一格打進 {_slotCounts[slotIndex]} 顆！{slot.Label} +{slot.Points} 分，額外獎勵 +{LastBonusPoints} 分！"
            : $"落入「{slot.Label}」，+{slot.Points} 分。同一格已進 {_slotCounts[slotIndex]} 顆。";

        if (BallsRemaining > 0)
        {
            ResetBall();
            Phase = GamePhase.Ready;
        }
        else if (Round < TotalRounds)
        {
            Phase = GamePhase.RoundComplete;
            Message = $"第 {Round} 局結束，本局 {RoundScore} 分，總分 {Score} 分。";
        }
        else
        {
            Phase = GamePhase.GameOver;
            Message = $"三局結束！總分 {Score} 分，獲得{PrizeName}。";
        }

        return slot;
    }

    private void UpdatePhysics(double dt)
    {
        VelocityY += Gravity * dt;
        VelocityX *= 1 - 0.08 * dt;
        VelocityY *= 1 - 0.015 * dt;
        BallX += VelocityX * dt;
        BallY += VelocityY * dt;

        if (BallX < BoardLayout.DividerX)
        {
            _enteredMainBoard = true;
        }

        CollideWithWalls();
        CollideWithDivider();
        CollideWithPins();
        CollideWithSlotDividers();
        CheckStuck(dt);
        CheckSettled();
    }

    private void CollideWithWalls()
    {
        var radius = BoardLayout.BallRadius;

        if (BallX < BoardLayout.BoardLeft + radius)
        {
            BallX = BoardLayout.BoardLeft + radius;
            VelocityX = Math.Abs(VelocityX) * 0.55;
        }

        if (BallX > BoardLayout.BoardRight - radius)
        {
            BallX = BoardLayout.BoardRight - radius;
            VelocityX = -Math.Abs(VelocityX) * 0.55;
        }

        if (BallY < BoardLayout.BoardTop + radius)
        {
            BallY = BoardLayout.BoardTop + radius;

            if (!_enteredMainBoard && BallX > BoardLayout.DividerX)
            {
                // 發射道頂端的弧形導軌，把彈珠往主盤面送。
                VelocityX = -(300 + Power * 1.5);
                VelocityY = Math.Abs(VelocityY) * 0.22;
            }
            else
            {
                VelocityY = Math.Abs(VelocityY) * 0.45;
            }
        }
    }

    private void CollideWithDivider()
    {
        if (BallY < BoardLayout.DividerTop)
        {
            return;
        }

        var radius = BoardLayout.BallRadius;
        var distance = BallX - BoardLayout.DividerX;

        if (Math.Abs(distance) >= radius)
        {
            return;
        }

        if (distance < 0)
        {
            BallX = BoardLayout.DividerX - radius;
            VelocityX = -Math.Abs(VelocityX) * 0.5;
        }
        else
        {
            BallX = BoardLayout.DividerX + radius;
            VelocityX = Math.Abs(VelocityX) * 0.5;
        }
    }

    private void CollideWithPins()
    {
        var collisionDistance = BoardLayout.BallRadius + BoardLayout.PinRadius;

        foreach (var pin in Pins)
        {
            var dx = BallX - pin.X;
            var dy = BallY - pin.Y;
            var distanceSquared = dx * dx + dy * dy;

            if (distanceSquared >= collisionDistance * collisionDistance || distanceSquared == 0)
            {
                continue;
            }

            var distance = Math.Sqrt(distanceSquared);
            var normalX = dx / distance;
            var normalY = dy / distance;

            BallX = pin.X + normalX * collisionDistance;
            BallY = pin.Y + normalY * collisionDistance;

            var velocityAlongNormal = VelocityX * normalX + VelocityY * normalY;
            if (velocityAlongNormal < 0)
            {
                const double restitution = 0.58;
                VelocityX -= (1 + restitution) * velocityAlongNormal * normalX;
                VelocityY -= (1 + restitution) * velocityAlongNormal * normalY;
            }

            VelocityX += (_random.NextDouble() - 0.5) * 24;

            if (pin.IsBonus && _hitBonusPins.Add(pin))
            {
                Score += 5;
                RoundScore += 5;
                Message = "碰到紅色獎勵釘，+5 分！";
            }
        }
    }

    private void CollideWithSlotDividers()
    {
        if (BallY < BoardLayout.SlotTop - BoardLayout.BallRadius)
        {
            return;
        }

        for (var i = 1; i < BoardLayout.Slots.Count; i++)
        {
            var dividerX = BoardLayout.BoardLeft + i * BoardLayout.SlotWidth;
            CollideWithVerticalSegment(dividerX, BoardLayout.SlotTop, BoardLayout.BoardBottom);
        }
    }

    private void CollideWithVerticalSegment(double x, double top, double bottom)
    {
        var closestY = Math.Clamp(BallY, top, bottom);
        var dx = BallX - x;
        var dy = BallY - closestY;
        var collisionDistance = BoardLayout.BallRadius + 4;
        var distanceSquared = dx * dx + dy * dy;

        if (distanceSquared >= collisionDistance * collisionDistance || distanceSquared == 0)
        {
            return;
        }

        var distance = Math.Sqrt(distanceSquared);
        var normalX = dx / distance;
        var normalY = dy / distance;

        BallX = x + normalX * collisionDistance;
        BallY = closestY + normalY * collisionDistance;

        var velocityAlongNormal = VelocityX * normalX + VelocityY * normalY;
        if (velocityAlongNormal < 0)
        {
            const double restitution = 0.45;
            VelocityX -= (1 + restitution) * velocityAlongNormal * normalX;
            VelocityY -= (1 + restitution) * velocityAlongNormal * normalY;
        }
    }

    private void CheckStuck(double dt)
    {
        var speedSquared = VelocityX * VelocityX + VelocityY * VelocityY;

        if (_enteredMainBoard && BallY < BoardLayout.SlotTop && speedSquared < 400)
        {
            _stuckSeconds += dt;

            if (_stuckSeconds > 1.5)
            {
                VelocityX += _random.NextDouble() > 0.5 ? 90 : -90;
                VelocityY += 60;
                _stuckSeconds = 0;
            }
        }
        else
        {
            _stuckSeconds = 0;
        }
    }

    private void CheckSettled()
    {
        if (!_enteredMainBoard &&
            BallX > BoardLayout.DividerX &&
            BallY >= BoardLayout.BallStartY &&
            VelocityY > 0)
        {
            BallsRemaining++;
            Power = 0;
            ResetBall();
            Phase = GamePhase.Ready;
            Message = "力道太弱，彈珠退回發射道，這顆不算！";
            return;
        }

        if (_enteredMainBoard && BallY >= BoardLayout.BoardBottom - BoardLayout.BallRadius)
        {
            SettleBallInSlot(BoardLayout.GetSlotIndex(BallX));
        }
    }

    private void ResetBall()
    {
        BallX = BoardLayout.BallStartX;
        BallY = BoardLayout.BallStartY;
        VelocityX = 0;
        VelocityY = 0;
        _enteredMainBoard = false;
        _stuckSeconds = 0;
    }
}
