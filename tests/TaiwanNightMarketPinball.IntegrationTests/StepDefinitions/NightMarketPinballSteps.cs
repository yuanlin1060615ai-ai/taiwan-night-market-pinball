using Reqnroll;
using TaiwanNightMarketPinball.Game;

namespace TaiwanNightMarketPinball.IntegrationTests.StepDefinitions;

[Binding]
public sealed class NightMarketPinballSteps
{
    private readonly PinballGame _game = new(seed: 42);
    private readonly Leaderboard _leaderboard = new();
    private Slot? _lastAwardedSlot;
    private int _launchPower;

    [Given("我開始一場新遊戲")]
    public void GivenIStartANewGame()
    {
        _game.StartNewGame();
    }

    [Given("排行榜已有 {int} 筆紀錄而且最低分是 {int} 分")]
    public void GivenLeaderboardHasRecords(int count, int lowestScore)
    {
        for (var i = 0; i < count; i++)
        {
            _leaderboard.Add($"舊玩家{i + 1}", lowestScore + i * 10);
        }
    }

    [When("我以 {int}% 力道發射彈珠")]
    public void WhenILaunchWithPower(int power)
    {
        _launchPower = power;
        Assert.True(_game.LaunchWithPower(power));
    }

    [When("我等待彈珠落定")]
    public void WhenIWaitForBallToSettle()
    {
        // 彈回發射道的球可以重打；力道足夠時重打到落入格子為止。
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Assert.True(_game.SimulateUntilSettled());
            if (_game.LastSlot is not null || _launchPower == 0)
            {
                return;
            }

            Assert.True(_game.LaunchWithPower(25 + (_launchPower - 25 + attempt + 1) % 76));
        }

        Assert.Fail("彈珠連續彈回發射道，無法落入格子。");
    }

    [When("我發射一顆彈珠並落入第 {int} 格")]
    public void WhenILaunchAndLandInSlot(int slotNumber)
    {
        LaunchAndSettle(slotNumber - 1);
    }

    [When("我連續發射 {int} 顆彈珠並全部落入第 {int} 格")]
    public void WhenILaunchManyAndLandInSameSlot(int ballCount, int slotNumber)
    {
        for (var i = 0; i < ballCount; i++)
        {
            LaunchAndSettle(slotNumber - 1);
        }
    }

    [When("我開始下一局")]
    public void WhenIStartNextRound()
    {
        Assert.True(_game.StartNextRound());
        Assert.Equal(GamePhase.CollectingBalls, _game.Phase);
        Assert.True(_game.SimulateUntilSettled());
    }

    [When("我完成三局而且每顆彈珠都落入第 {int} 格")]
    public void WhenICompleteThreeRounds(int slotNumber)
    {
        for (var round = 1; round <= PinballGame.TotalRounds; round++)
        {
            for (var ball = 0; ball < PinballGame.BallsPerRound; ball++)
            {
                LaunchAndSettle(slotNumber - 1);
            }

            if (round < PinballGame.TotalRounds)
            {
                Assert.True(_game.StartNextRound());
                Assert.True(_game.SimulateUntilSettled());
            }
        }
    }

    [When("玩家 {string}以 {int} 分登榜")]
    public void WhenPlayerEntersLeaderboard(string playerId, int score)
    {
        _leaderboard.Add(playerId, score);
    }

    [Then("我應該在第 {int} 局")]
    public void ThenIShouldBeInRound(int expected)
    {
        Assert.Equal(expected, _game.Round);
    }

    [Then("我應該有 {int} 顆彈珠")]
    public void ThenIShouldHaveBalls(int expected)
    {
        Assert.Equal(expected, _game.BallsRemaining);
    }

    [Then("我的總分應該是 {int} 分")]
    public void ThenMyScoreShouldBe(int expected)
    {
        Assert.Equal(expected, _game.Score);
    }

    [Then("我的總分應該至少是 {int} 分")]
    public void ThenMyScoreShouldBeAtLeast(int expected)
    {
        Assert.True(_game.Score >= expected);
    }

    [Then("我應該得到 {int} 分")]
    public void ThenIShouldReceivePoints(int expected)
    {
        Assert.NotNull(_lastAwardedSlot);
        Assert.Equal(expected, _lastAwardedSlot.Points);
    }

    [Then("額外獎勵應該是 {int} 分")]
    public void ThenBonusShouldBe(int expected)
    {
        Assert.Equal(expected, _game.LastBonusPoints);
    }

    [Then("遊戲應該等待發射")]
    public void ThenGameShouldWaitForLaunch()
    {
        Assert.Equal(GamePhase.Ready, _game.Phase);
    }

    [Then("這一局應該結束")]
    public void ThenRoundShouldBeComplete()
    {
        Assert.Equal(GamePhase.RoundComplete, _game.Phase);
    }

    [Then("遊戲應該結束")]
    public void ThenGameShouldBeOver()
    {
        Assert.Equal(GamePhase.GameOver, _game.Phase);
    }

    [Then("畫面應該提示力道太弱")]
    public void ThenMessageShouldSayLaunchWasTooWeak()
    {
        Assert.Contains("力道太弱", _game.Message);
    }

    [Then("彈珠應該落入其中一個獎勵格")]
    public void ThenBallShouldLandInASlot()
    {
        Assert.NotNull(_game.LastSlot);
    }

    [Then("排行榜應該只有 {int} 筆紀錄")]
    public void ThenLeaderboardShouldHaveRecords(int expected)
    {
        Assert.Equal(expected, _leaderboard.Entries.Count);
    }

    [Then("排行榜第一名應該是 {string}")]
    public void ThenLeaderboardLeaderShouldBe(string expected)
    {
        Assert.Equal(expected, _leaderboard.Entries[0].PlayerId);
    }

    [Then("排行榜最低分應該高於 {int} 分")]
    public void ThenLeaderboardLowestScoreShouldBeHigherThan(int expected)
    {
        Assert.True(_leaderboard.Entries[^1].Score > expected);
    }

    [Then("第 {int} 格裡應該直立留著 {int} 顆彈珠")]
    public void ThenSlotShouldContainStackedBalls(int slotNumber, int expected)
    {
        var settled = _game.Balls
            .Where(ball => ball.State == BoardBallState.Settled && ball.SlotIndex == slotNumber - 1)
            .ToArray();

        Assert.Equal(expected, settled.Length);
        Assert.All(settled, ball => Assert.Equal(settled[0].X, ball.X));
        Assert.Equal(PinballGame.BallsPerRound, _game.Balls.Count);
    }

    private void LaunchAndSettle(int slotIndex)
    {
        Assert.True(_game.LaunchWithPower(85));
        _lastAwardedSlot = _game.SettleBallInSlot(slotIndex);
        Assert.True(_game.SimulateUntilSettled());
    }
}
