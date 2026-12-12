using TaiwanNightMarketPinball.Game;

namespace TaiwanNightMarketPinball.UnitTests;

public sealed class PinballGameTests
{
    [Fact]
    public void NewGame_StartsRoundOneWithTwelveBalls()
    {
        var game = new PinballGame(seed: 42);

        Assert.Equal(1, game.Round);
        Assert.Equal(PinballGame.BallsPerRound, game.BallsRemaining);
        Assert.Equal(12, game.BallsRemaining);
        Assert.Equal(0, game.Score);
        Assert.Equal(0, game.RoundScore);
        Assert.Equal(GamePhase.Ready, game.Phase);
        Assert.All(game.SlotCounts, count => Assert.Equal(0, count));
    }

    [Fact]
    public void ChargePower_StartsAtTwentyFiveAndPingPongsToOneHundred()
    {
        var game = new PinballGame(seed: 42);

        Assert.True(game.BeginCharge());
        Assert.Equal(25, game.Power);

        game.UpdateCharge(2);
        Assert.Equal(100, game.Power);

        game.UpdateCharge(1);
        Assert.Equal(55, game.Power);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(50)]
    [InlineData(100)]
    public void NormalLaunchPower_EntersBoardAndSettles(int power)
    {
        var game = new PinballGame(seed: 42);

        LaunchUntilSettledInSlot(game, power);

        Assert.NotNull(game.LastSlot);
        Assert.Equal(11, game.BallsRemaining);
    }

    [Fact]
    public void ReleasingLaunch_ConsumesOneBall()
    {
        var game = new PinballGame(seed: 42);

        Assert.True(game.LaunchWithPower(85));

        Assert.Equal(11, game.BallsRemaining);
        Assert.Equal(GamePhase.BallInPlay, game.Phase);
    }

    [Fact]
    public void WeakLaunch_ReturnsBallWithoutConsumingIt()
    {
        var game = new PinballGame(seed: 42);

        Assert.True(game.LaunchWithPower(0));
        Assert.True(game.SimulateUntilSettled());

        Assert.Equal(12, game.BallsRemaining);
        Assert.Equal(GamePhase.Ready, game.Phase);
        Assert.Contains("力道太弱", game.Message);
    }

    [Theory]
    [InlineData(60, 0)]
    [InlineData(180, 1)]
    [InlineData(335, 3)]
    [InlineData(600, 6)]
    public void SlotIndex_MapsBallPositionToExpectedSlot(double ballX, int expectedSlot)
    {
        Assert.Equal(expectedSlot, BoardLayout.GetSlotIndex(ballX));
    }

    [Fact]
    public void CenterSlot_AwardsSixtyPointsButNoExtraBalls()
    {
        var game = new PinballGame(seed: 42);
        game.LaunchWithPower(85);

        var slot = game.SettleBallInSlot(3);

        Assert.Equal(60, slot.Points);
        Assert.Equal(60, game.Score);
        Assert.Equal(60, game.RoundScore);
        Assert.Equal(11, game.BallsRemaining);
        Assert.Equal(1, game.SlotCounts[3]);
    }

    [Fact]
    public void FourthBallInSameSlot_AwardsTenTimesSlotPointsAsBonus()
    {
        var game = new PinballGame(seed: 42);

        for (var i = 0; i < 4; i++)
        {
            game.LaunchWithPower(85);
            game.SettleBallInSlot(3);
            Assert.True(game.SimulateUntilSettled());
        }

        Assert.Equal(4, game.SlotCounts[3]);
        Assert.Equal(600, game.LastBonusPoints);
        Assert.Equal(840, game.Score);
        Assert.Equal(8, game.BallsRemaining);
    }

    [Fact]
    public void EighthBallInSameSlot_AwardsBonusAgain()
    {
        var game = new PinballGame(seed: 42);

        for (var i = 0; i < 8; i++)
        {
            game.LaunchWithPower(85);
            game.SettleBallInSlot(0);
            Assert.True(game.SimulateUntilSettled());
        }

        Assert.Equal(100, game.LastBonusPoints);
        Assert.Equal(280, game.Score);
    }

    [Fact]
    public void TwelveBalls_EndsRoundAndNextRoundResetsBallsAndSlotCounts()
    {
        var game = new PinballGame(seed: 42);

        for (var i = 0; i < PinballGame.BallsPerRound; i++)
        {
            game.LaunchWithPower(85);
            game.SettleBallInSlot(0);
            Assert.True(game.SimulateUntilSettled());
        }

        Assert.Equal(GamePhase.RoundComplete, game.Phase);
        Assert.Equal(0, game.BallsRemaining);
        Assert.Equal(420, game.Score);

        Assert.True(game.StartNextRound());
        Assert.Equal(GamePhase.CollectingBalls, game.Phase);
        Assert.Equal(PinballGame.BallsPerRound, game.Balls.Count);
        Assert.True(game.SimulateUntilSettled());

        Assert.Equal(2, game.Round);
        Assert.Equal(12, game.BallsRemaining);
        Assert.Equal(0, game.RoundScore);
        Assert.Equal(420, game.Score);
        Assert.All(game.SlotCounts, count => Assert.Equal(0, count));
        Assert.Equal(GamePhase.Ready, game.Phase);
    }

    [Fact]
    public void ThreeRounds_EndGameAfterThirtySixBalls()
    {
        var game = new PinballGame(seed: 42);

        for (var round = 1; round <= PinballGame.TotalRounds; round++)
        {
            for (var ball = 0; ball < PinballGame.BallsPerRound; ball++)
            {
                Assert.True(game.LaunchWithPower(85));
                game.SettleBallInSlot(0);
                Assert.True(game.SimulateUntilSettled());
            }

            if (round < PinballGame.TotalRounds)
            {
                Assert.Equal(GamePhase.RoundComplete, game.Phase);
                Assert.True(game.StartNextRound());
                Assert.True(game.SimulateUntilSettled());
            }
        }

        Assert.Equal(3, game.Round);
        Assert.Equal(0, game.BallsRemaining);
        Assert.Equal(GamePhase.GameOver, game.Phase);
        Assert.Equal(1260, game.Score);
        Assert.False(game.LaunchWithPower(85));
    }

    [Fact]
    public void StrongLaunch_EntersBoardAndSettlesInASlot()
    {
        var game = new PinballGame(seed: 42);

        LaunchUntilSettledInSlot(game, 85);

        Assert.Equal(GamePhase.Ready, game.Phase);
        Assert.Equal(11, game.BallsRemaining);
        Assert.True(game.Score >= 10);
        Assert.NotNull(game.LastSlot);
    }

    [Fact]
    public void SettledBalls_StayStackedVerticallyInSlot()
    {
        var game = new PinballGame(seed: 42);

        for (var i = 0; i < 4; i++)
        {
            Assert.True(game.LaunchWithPower(85));
            game.SettleBallInSlot(3);
            Assert.True(game.SimulateUntilSettled());
        }

        var settled = game.Balls
            .Where(ball => ball.State == BoardBallState.Settled)
            .OrderByDescending(ball => ball.Y)
            .ToArray();

        Assert.Equal(4, settled.Length);
        Assert.All(settled, ball => Assert.Equal(settled[0].X, ball.X));
        Assert.Equal(BoardLayout.BoardBottom - BoardLayout.BallRadius, settled[0].Y);
        Assert.Equal(
            BoardLayout.SlotTop + BoardLayout.BallRadius,
            settled[^1].Y,
            precision: 0);
        Assert.Equal(PinballGame.BallsPerRound, game.Balls.Count);
        Assert.Equal(GamePhase.Ready, game.Phase);
    }

    [Fact]
    public void LaunchDistribution_DoesNotConcentrateInFirstSlotByLauncher()
    {
        var counts = new int[BoardLayout.Slots.Count];
        var launchIndex = 0;

        for (var gameIndex = 0; gameIndex < 20; gameIndex++)
        {
            var game = new PinballGame(seed: 1000 + gameIndex);
            for (var ball = 0; ball < PinballGame.BallsPerRound; ball++, launchIndex++)
            {
                var before = game.SlotCounts.ToArray();
                var power = 25 + launchIndex * 37 % 76;
                LaunchUntilSettledInSlot(game, power);

                var slotIndex = Enumerable.Range(0, counts.Length)
                    .Single(i => game.SlotCounts[i] == before[i] + 1);
                counts[slotIndex]++;
            }
        }

        Assert.Equal(240, counts.Sum());
        Assert.All(counts, count => Assert.InRange(count, 12, 72));
    }

    [Fact]
    public void WaitingBalls_QueueAgainstRightSideOfTrough()
    {
        var game = new PinballGame(seed: 42);

        var waiting = game.Balls
            .Where(ball => ball.State == BoardBallState.Waiting)
            .ToArray();

        Assert.Equal(11, waiting.Length);
        Assert.Equal(BoardLayout.GetTroughBallX(0), waiting.Max(ball => ball.X));
        Assert.All(waiting, ball => Assert.True(ball.X > BoardLayout.GetTroughBallX(10) - 1));

        // 打完一顆、下一顆上球後，其餘彈珠往右補位，仍全部靠右。
        Assert.True(game.LaunchWithPower(85));
        game.SettleBallInSlot(3);
        Assert.True(game.SimulateUntilSettled());

        waiting = game.Balls
            .Where(ball => ball.State == BoardBallState.Waiting)
            .ToArray();
        Assert.Equal(10, waiting.Length);
        Assert.Equal(BoardLayout.GetTroughBallX(0), waiting.Max(ball => ball.X), precision: 0);
    }

    [Fact]
    public void BallBouncingBackToLauncher_CanBeLaunchedAgain()
    {
        var game = new PinballGame(seed: 42);
        Assert.True(game.LaunchWithPower(85));
        Assert.Equal(11, game.BallsRemaining);

        var ball = game.Balls.Single(ball => ball.State == BoardBallState.InPlay);

        // 先進主盤面，再彈回發射道落回發射位置。
        ball.X = 500;
        ball.Y = 300;
        game.VelocityX = 0;
        game.VelocityY = 0;
        game.Update(1d / 240d);

        ball.X = BoardLayout.BallStartX;
        ball.Y = BoardLayout.BallStartY + 5;
        game.VelocityX = 0;
        game.VelocityY = 120;
        game.Update(1d / 240d);

        Assert.Equal(GamePhase.Ready, game.Phase);
        Assert.Equal(12, game.BallsRemaining);
        Assert.Contains("可以重打", game.Message);
        Assert.True(game.LaunchWithPower(85));
    }

    private static void LaunchUntilSettledInSlot(PinballGame game, double power)
    {
        // 彈回發射道的球可以重打；重打時換力道，直到落入格子為止。
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Assert.True(game.LaunchWithPower(25 + (power - 25 + attempt) % 76));
            Assert.True(game.SimulateUntilSettled());
            if (game.LastSlot is not null)
            {
                return;
            }
        }

        Assert.Fail("彈珠連續彈回發射道，無法落入格子。");
    }

    [Theory]
    [InlineData(899, "安慰獎")]
    [InlineData(900, "小獎")]
    [InlineData(1800, "中獎")]
    [InlineData(3000, "大獎")]
    public void PrizeName_UsesExpectedThresholds(int score, string expected)
    {
        Assert.Equal(expected, BoardLayout.GetPrizeName(score));
    }
}

public sealed class LeaderboardTests
{
    [Fact]
    public void Add_SortsByScoreDescendingAndReturnsRank()
    {
        var leaderboard = new Leaderboard();

        leaderboard.Add("阿明", 1000);
        var rank = leaderboard.Add("小玉", 1500);
        leaderboard.Add("阿哲", 1200);

        Assert.Equal(1, rank);
        Assert.Equal(
            new[] { "小玉", "阿哲", "阿明" },
            leaderboard.Entries.Select(entry => entry.PlayerId));
    }

    [Fact]
    public void Add_KeepsOnlyTopTen()
    {
        var leaderboard = new Leaderboard();

        for (var score = 100; score <= 1200; score += 100)
        {
            leaderboard.Add($"玩家{score}", score);
        }

        Assert.Equal(10, leaderboard.Entries.Count);
        Assert.Equal(1200, leaderboard.Entries[0].Score);
        Assert.Equal(300, leaderboard.Entries[^1].Score);
        Assert.False(leaderboard.Qualifies(300));
        Assert.True(leaderboard.Qualifies(301));
    }

    [Fact]
    public void Add_RejectsBlankOrTooLongPlayerId()
    {
        var leaderboard = new Leaderboard();

        Assert.Throws<ArgumentException>(() => leaderboard.Add("  ", 100));
        Assert.Throws<ArgumentException>(() => leaderboard.Add(new string('玩', 17), 100));
    }
}
