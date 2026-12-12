namespace TaiwanNightMarketPinball.Game;

public enum GamePhase
{
    Ready,
    Charging,
    BallInPlay,
    LoadingBall,
    CollectingBalls,
    RoundComplete,
    GameOver
}

public enum BoardBallState
{
    Waiting,
    Loading,
    Ready,
    InPlay,
    Settled,
    Collecting
}

public sealed class BoardBall
{
    internal BoardBall(double x, double y, BoardBallState state)
    {
        X = x;
        Y = y;
        State = state;
    }

    public double X { get; internal set; }
    public double Y { get; internal set; }
    public BoardBallState State { get; internal set; }
    public int? SlotIndex { get; internal set; }

    internal double VelocityY { get; set; }
    internal double TargetX { get; set; }
    internal int LoadingStage { get; set; }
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
    private readonly List<BoardBall> _balls = new();
    private readonly int[] _slotCounts = new int[BoardLayout.Slots.Count];
    private BoardBall _activeBall = null!;
    private double _chargeDirection = 1;
    private double _stuckSeconds;
    private bool _enteredMainBoard;
    private int? _lockedSlotIndex;
    private int _bonusPointsThisLaunch;
    private double _collectionSeconds;
    private bool _collectionStartsNewGame;

    public PinballGame(int seed = 20261211)
    {
        _random = new Random(seed);
        Pins = BoardLayout.CreatePins();
        ResetBallsToTroughAndLauncher();
        Round = 1;
        Score = 0;
        BallsRemaining = BallsPerRound;
        Phase = GamePhase.Ready;
        Message = "第一局開始，按住蓄力，放開射出彈珠！";
    }

    public IReadOnlyList<Pin> Pins { get; }
    public IReadOnlyList<BoardBall> Balls => _balls;
    public GamePhase Phase { get; private set; }
    public int Round { get; private set; } = 1;
    public int BallsRemaining { get; private set; }
    public int Score { get; private set; }
    public int RoundScore { get; private set; }
    public IReadOnlyList<int> SlotCounts => _slotCounts;
    public int LastBonusPoints { get; private set; }
    public double Power { get; private set; }
    public double BallX => _activeBall.X;
    public double BallY => _activeBall.Y;
    public double VelocityX { get; internal set; }
    public double VelocityY { get; internal set; }

    /// <summary>0 表示橫桿完全托住格子，1 表示橫桿已完全抽掉。</summary>
    public double SupportBarOffset { get; private set; }

    public Slot? LastSlot { get; private set; }
    public string Message { get; private set; } = "按住蓄力，放開射出彈珠！";
    public string PrizeName => BoardLayout.GetPrizeName(Score);

    public void StartNewGame()
    {
        if (Phase == GamePhase.CollectingBalls)
        {
            _collectionStartsNewGame = true;
            return;
        }

        var hasPlayedBalls = _balls.Any(ball => ball.State == BoardBallState.Settled) ||
                             Phase == GamePhase.BallInPlay;
        if (!hasPlayedBalls)
        {
            Round = 1;
            Score = 0;
            RoundScore = 0;
            BallsRemaining = BallsPerRound;
            Power = 0;
            LastSlot = null;
            LastBonusPoints = 0;
            Array.Clear(_slotCounts);
            ResetBallsToTroughAndLauncher();
            SupportBarOffset = 0;
            Phase = GamePhase.Ready;
            Message = "第一局開始，按住蓄力，放開射出彈珠！";
            return;
        }

        BeginCollection(startsNewGame: true);
    }

    public bool StartNextRound()
    {
        if (Phase != GamePhase.RoundComplete || Round >= TotalRounds)
        {
            return false;
        }

        BeginCollection(startsNewGame: false);
        return true;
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
        return Phase == GamePhase.Charging && LaunchWithPower(Power);
    }

    public bool LaunchWithPower(double power)
    {
        if (Phase is not (GamePhase.Ready or GamePhase.Charging) || BallsRemaining <= 0)
        {
            return false;
        }

        Power = Math.Clamp(power, 0, 100);
        BallsRemaining--;
        _activeBall.X = BoardLayout.BallStartX;
        _activeBall.Y = BoardLayout.BallStartY;
        _activeBall.State = BoardBallState.InPlay;
        _activeBall.SlotIndex = null;
        VelocityX = 0;
        VelocityY = -(950 + Power * 5.5);
        _enteredMainBoard = false;
        _lockedSlotIndex = null;
        _stuckSeconds = 0;
        _hitBonusPins.Clear();
        _bonusPointsThisLaunch = 0;
        LastSlot = null;
        LastBonusPoints = 0;
        Phase = GamePhase.BallInPlay;
        Message = "彈珠出發！";
        return true;
    }

    public void Update(double deltaSeconds)
    {
        if (deltaSeconds <= 0)
        {
            return;
        }

        if (Phase == GamePhase.Charging)
        {
            UpdateCharge(deltaSeconds);
            return;
        }

        if (Phase == GamePhase.LoadingBall)
        {
            UpdateLoadingBall(deltaSeconds);
            return;
        }

        if (Phase == GamePhase.CollectingBalls)
        {
            UpdateCollection(deltaSeconds);
            return;
        }

        if (Phase != GamePhase.BallInPlay)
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

        while (Phase is GamePhase.BallInPlay or GamePhase.LoadingBall or GamePhase.CollectingBalls &&
               elapsed < maxSeconds)
        {
            Update(step);
            elapsed += step;
        }

        return Phase is not (GamePhase.BallInPlay or GamePhase.LoadingBall or GamePhase.CollectingBalls);
    }

    /// <summary>
    /// 直接結算一顆落入指定格子的彈珠。遊戲物理結算與整合測試共用此規則。
    /// 結算後彈珠留在格子裡，下一顆再從底部球槽滾到發射道。
    /// </summary>
    public Slot SettleBallInSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= BoardLayout.Slots.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex));
        }

        var slot = BoardLayout.Slots[slotIndex];
        var settledPosition = BoardLayout.GetSettledBallPosition(slotIndex, _slotCounts[slotIndex]);

        LastSlot = slot;
        _slotCounts[slotIndex]++;
        _activeBall.X = settledPosition.X;
        _activeBall.Y = settledPosition.Y;
        _activeBall.State = BoardBallState.Settled;
        _activeBall.SlotIndex = slotIndex;
        VelocityX = 0;
        VelocityY = 0;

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
            BeginLoadingNextBall();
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

    private void ResetBallsToTroughAndLauncher()
    {
        _balls.Clear();

        for (var i = 0; i < BallsPerRound - 1; i++)
        {
            _balls.Add(new BoardBall(
                BoardLayout.GetTroughBallX(i),
                BoardLayout.TroughY,
                BoardBallState.Waiting));
        }

        _activeBall = new BoardBall(
            BoardLayout.BallStartX,
            BoardLayout.BallStartY,
            BoardBallState.Ready);
        _balls.Add(_activeBall);
        VelocityX = 0;
        VelocityY = 0;
        _enteredMainBoard = false;
        _lockedSlotIndex = null;
        _stuckSeconds = 0;
    }

    private void BeginLoadingNextBall()
    {
        var nextBall = _balls.Where(ball => ball.State == BoardBallState.Waiting).MaxBy(ball => ball.X);
        if (nextBall is null)
        {
            Phase = GamePhase.Ready;
            return;
        }

        _activeBall = nextBall;
        _activeBall.State = BoardBallState.Loading;
        _activeBall.LoadingStage = 0;

        // 其餘球槽彈珠往右補位，維持全部靠右排隊。
        var waitingIndex = 0;
        foreach (var ball in _balls
                     .Where(ball => ball.State == BoardBallState.Waiting)
                     .OrderByDescending(ball => ball.X))
        {
            ball.TargetX = BoardLayout.GetTroughBallX(waitingIndex++);
        }

        Phase = GamePhase.LoadingBall;
    }

    private void UpdateLoadingBall(double deltaSeconds)
    {
        foreach (var ball in _balls.Where(ball => ball.State == BoardBallState.Waiting))
        {
            var dx = ball.TargetX - ball.X;
            var maxMove = 420 * deltaSeconds;
            ball.X += Math.Clamp(dx, -maxMove, maxMove);
        }

        const double speed = 560;
        var remainingDistance = speed * deltaSeconds;

        while (remainingDistance > 0 && Phase == GamePhase.LoadingBall)
        {
            var target = _activeBall.LoadingStage == 0
                ? (X: BoardLayout.BallStartX, Y: BoardLayout.TroughY)
                : (X: BoardLayout.BallStartX, Y: BoardLayout.BallStartY);
            var dx = target.X - _activeBall.X;
            var dy = target.Y - _activeBall.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);

            if (distance <= remainingDistance)
            {
                _activeBall.X = target.X;
                _activeBall.Y = target.Y;
                remainingDistance -= distance;

                if (_activeBall.LoadingStage == 0)
                {
                    _activeBall.LoadingStage = 1;
                }
                else
                {
                    _activeBall.State = BoardBallState.Ready;
                    Power = 0;
                    Phase = GamePhase.Ready;
                }
            }
            else
            {
                _activeBall.X += dx / distance * remainingDistance;
                _activeBall.Y += dy / distance * remainingDistance;
                remainingDistance = 0;
            }
        }
    }

    private void BeginCollection(bool startsNewGame)
    {
        _collectionStartsNewGame = startsNewGame;
        _collectionSeconds = 0;
        SupportBarOffset = 0;
        Phase = GamePhase.CollectingBalls;
        Message = startsNewGame
            ? "抽掉橫桿，彈珠回到最底下，重新開局…"
            : "抽掉橫桿，彈珠回到最底下…";

        var troughIndex = 0;
        foreach (var ball in _balls.OrderByDescending(ball => ball.X).ThenBy(ball => ball.Y))
        {
            ball.State = BoardBallState.Collecting;
            ball.SlotIndex = null;
            ball.VelocityY = 0;
            ball.TargetX = BoardLayout.GetTroughBallX(troughIndex++);
        }
    }

    private void UpdateCollection(double deltaSeconds)
    {
        const double barPullSeconds = 0.45;
        const double fallStartSeconds = barPullSeconds;
        const double barReturnStartSeconds = 1.35;
        const double barReturnEndSeconds = 1.8;

        _collectionSeconds += deltaSeconds;

        if (_collectionSeconds < barPullSeconds)
        {
            SupportBarOffset = _collectionSeconds / barPullSeconds;
            return;
        }

        SupportBarOffset = _collectionSeconds < barReturnStartSeconds
            ? 1
            : Math.Max(0, 1 - (_collectionSeconds - barReturnStartSeconds) /
                              (barReturnEndSeconds - barReturnStartSeconds));

        if (_collectionSeconds >= fallStartSeconds)
        {
            foreach (var ball in _balls)
            {
                if (ball.Y < BoardLayout.TroughY)
                {
                    ball.VelocityY += Gravity * 1.35 * deltaSeconds;
                    ball.Y = Math.Min(BoardLayout.TroughY, ball.Y + ball.VelocityY * deltaSeconds);
                }

                // 落下時同時往底部球槽的位置靠攏，不瞬間跳位。
                var dx = ball.TargetX - ball.X;
                var maxMove = 420 * deltaSeconds;
                ball.X += Math.Clamp(dx, -maxMove, maxMove);
            }
        }

        if (_collectionSeconds < barReturnEndSeconds ||
            _balls.Any(ball => ball.Y < BoardLayout.TroughY || Math.Abs(ball.X - ball.TargetX) > 0.5))
        {
            return;
        }

        foreach (var ball in _balls)
        {
            ball.X = ball.TargetX;
            ball.Y = BoardLayout.TroughY;
            ball.State = BoardBallState.Waiting;
            ball.VelocityY = 0;
        }

        SupportBarOffset = 0;

        if (_collectionStartsNewGame)
        {
            Round = 1;
            Score = 0;
        }
        else
        {
            Round++;
        }

        RoundScore = 0;
        BallsRemaining = BallsPerRound;
        Power = 0;
        LastSlot = null;
        LastBonusPoints = 0;
        Array.Clear(_slotCounts);
        Message = _collectionStartsNewGame
            ? "第一局開始，按住蓄力，放開射出彈珠！"
            : $"第 {Round} 局開始，固定 {BallsPerRound} 顆彈珠！";
        _collectionStartsNewGame = false;
        BeginLoadingNextBall();
    }

    private void UpdatePhysics(double dt)
    {
        VelocityY += Gravity * dt;
        VelocityX *= 1 - 0.08 * dt;
        VelocityY *= 1 - 0.015 * dt;
        _activeBall.X += VelocityX * dt;
        _activeBall.Y += VelocityY * dt;

        if (_activeBall.X < BoardLayout.DividerX)
        {
            _enteredMainBoard = true;
        }

        CollideWithWalls();
        CollideWithDivider();

        if (_lockedSlotIndex is null)
        {
            CollideWithPins();
            CollideWithSlotDividers();
            CheckStuck(dt);
        }
        else
        {
            GuideBallIntoSettledPosition(dt);
        }

        CheckSettled();
    }

    private void GuideBallIntoSettledPosition(double dt)
    {
        var slotIndex = _lockedSlotIndex!.Value;
        var target = BoardLayout.GetSettledBallPosition(slotIndex, _slotCounts[slotIndex]);

        // 進格後沿格子滑到堆疊位置，避免穿過已留在格內的彈珠。
        var dx = target.X - _activeBall.X;
        VelocityX = Math.Clamp(dx * 10, -260, 260);
        _activeBall.X += VelocityX * dt;
        VelocityY = Math.Max(VelocityY, 180);
    }

    private void CollideWithWalls()
    {
        var radius = BoardLayout.BallRadius;

        if (_activeBall.X < BoardLayout.BoardLeft + radius)
        {
            _activeBall.X = BoardLayout.BoardLeft + radius;
            VelocityX = Math.Abs(VelocityX) * 0.55;
        }

        if (_activeBall.X > BoardLayout.BoardRight - radius)
        {
            _activeBall.X = BoardLayout.BoardRight - radius;
            VelocityX = -Math.Abs(VelocityX) * 0.55;
        }

        if (_activeBall.Y < BoardLayout.BoardTop + radius)
        {
            _activeBall.Y = BoardLayout.BoardTop + radius;

            if (!_enteredMainBoard && _activeBall.X > BoardLayout.DividerX)
            {
                // 頂端弧形導軌把彈珠送往主盤面中段；力道越大送得越左。
                // 配合對稱釘陣，模擬中各格進球率約 12%–18%，
                // 不再有約六成擠進靠發射道第一格的右側通道。
                VelocityX = -(360 + Power * 3);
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
        if (_activeBall.Y < BoardLayout.DividerTop)
        {
            return;
        }

        var radius = BoardLayout.BallRadius;
        var distance = _activeBall.X - BoardLayout.DividerX;

        if (Math.Abs(distance) >= radius)
        {
            return;
        }

        if (distance < 0)
        {
            _activeBall.X = BoardLayout.DividerX - radius;
            VelocityX = -Math.Abs(VelocityX) * 0.5;
        }
        else
        {
            _activeBall.X = BoardLayout.DividerX + radius;
            VelocityX = Math.Abs(VelocityX) * 0.5;
        }
    }

    private void CollideWithPins()
    {
        var collisionDistance = BoardLayout.BallRadius + BoardLayout.PinRadius;

        foreach (var pin in Pins)
        {
            var dx = _activeBall.X - pin.X;
            var dy = _activeBall.Y - pin.Y;
            var distanceSquared = dx * dx + dy * dy;

            if (distanceSquared >= collisionDistance * collisionDistance || distanceSquared == 0)
            {
                continue;
            }

            var distance = Math.Sqrt(distanceSquared);
            var normalX = dx / distance;
            var normalY = dy / distance;

            _activeBall.X = pin.X + normalX * collisionDistance;
            _activeBall.Y = pin.Y + normalY * collisionDistance;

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
                _bonusPointsThisLaunch += 5;
                Message = "碰到紅色獎勵釘，+5 分！";
            }
        }
    }

    private void CollideWithSlotDividers()
    {
        if (_activeBall.Y < BoardLayout.SlotTop - BoardLayout.BallRadius)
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
        var closestY = Math.Clamp(_activeBall.Y, top, bottom);
        var dx = _activeBall.X - x;
        var dy = _activeBall.Y - closestY;
        var collisionDistance = BoardLayout.BallRadius + 4;
        var distanceSquared = dx * dx + dy * dy;

        if (distanceSquared >= collisionDistance * collisionDistance || distanceSquared == 0)
        {
            return;
        }

        var distance = Math.Sqrt(distanceSquared);
        var normalX = dx / distance;
        var normalY = dy / distance;

        _activeBall.X = x + normalX * collisionDistance;
        _activeBall.Y = closestY + normalY * collisionDistance;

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

        if (_enteredMainBoard && _activeBall.Y < BoardLayout.SlotTop && speedSquared < 400)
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
        // 打出去又彈回發射道（包含進過主盤面再彈回來）都不算，
        // 彈珠回到發射位置，可以直接重打。
        if (_activeBall.X > BoardLayout.DividerX &&
            _activeBall.Y >= BoardLayout.BallStartY &&
            VelocityY > 0)
        {
            var hadEnteredMainBoard = _enteredMainBoard;
            BallsRemaining++;
            Score -= _bonusPointsThisLaunch;
            RoundScore -= _bonusPointsThisLaunch;
            _bonusPointsThisLaunch = 0;
            Power = 0;
            _activeBall.X = BoardLayout.BallStartX;
            _activeBall.Y = BoardLayout.BallStartY;
            _activeBall.State = BoardBallState.Ready;
            VelocityX = 0;
            VelocityY = 0;
            _enteredMainBoard = false;
            _lockedSlotIndex = null;
            _stuckSeconds = 0;
            Phase = GamePhase.Ready;
            Message = hadEnteredMainBoard
                ? "彈珠彈回發射道，這顆不算，可以重打！"
                : "力道太弱，彈珠退回發射道，這顆不算，可以重打！";
            return;
        }

        if (!_enteredMainBoard)
        {
            return;
        }

        if (_lockedSlotIndex is null &&
            _activeBall.X < BoardLayout.DividerX &&
            _activeBall.Y >= BoardLayout.SlotTop)
        {
            _lockedSlotIndex = BoardLayout.GetSlotIndex(_activeBall.X);
        }

        if (_lockedSlotIndex is { } slotIndex)
        {
            var target = BoardLayout.GetSettledBallPosition(slotIndex, _slotCounts[slotIndex]);
            if (_activeBall.Y >= target.Y)
            {
                SettleBallInSlot(slotIndex);
            }
        }
    }
}
