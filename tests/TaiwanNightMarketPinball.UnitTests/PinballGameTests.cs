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

        Assert.True(game.LaunchWithPower(power));
        Assert.True(game.SimulateUntilSettled());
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
        }

        Assert.Equal(GamePhase.RoundComplete, game.Phase);
        Assert.Equal(0, game.BallsRemaining);
        Assert.Equal(420, game.Score);

        Assert.True(game.StartNextRound());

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
            }

            if (round < PinballGame.TotalRounds)
            {
                Assert.Equal(GamePhase.RoundComplete, game.Phase);
                Assert.True(game.StartNextRound());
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

        Assert.True(game.LaunchWithPower(85));
        Assert.True(game.SimulateUntilSettled());

        Assert.Equal(GamePhase.Ready, game.Phase);
        Assert.Equal(11, game.BallsRemaining);
        Assert.True(game.Score >= 10);
        Assert.NotNull(game.LastSlot);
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
