# 台灣夜市彈珠台

經典台灣夜市打彈珠遊戲，使用 **Blazor WebAssembly + .NET 10** 開發。遊戲物理與規則寫在獨立的 C# 類別庫中，前端用 Canvas 繪製彈珠台。

## 玩法

- 每場共三局，每局固定 12 顆彈珠，36 顆打完後結算總分。
- 按住「按住蓄力，放開射出」按鈕或空白鍵蓄力，放開後射出彈珠。
- 力道太弱或打出去又彈回發射道，該顆不算，可以直接重打。
- 七個格子分別為 10、20、30、60、30、20、10 分；落入格子只得分，不再獎勵彈珠。
- 同一局同一格每打進 4 顆，額外得到該格 10 倍分數；第 8、12 顆也會再次觸發。
- 碰到紅色獎勵釘可額外 +5 分。
- 打過的彈珠留在格子裡直立堆疊，四顆剛好填滿一欄；第五顆起往左右欄堆。
- 未打的彈珠在底部球槽全部靠右排隊，依序滾到發射道，其餘彈珠自動往右補位，不會突然出現或消失。
- 下一局時抽掉格子下方的橫桿，彈珠落回底部球槽，再重新上球。
- 三局結束後可輸入 ID 登上前十排行榜。排行榜保存在瀏覽器 localStorage，同一台裝置重新整理後仍保留。

## 美術風格

中國古風木製彈珠台：牌樓、紅柱、瓦簷、福字燈籠、木紋台面、水墨遠山與宣紙色背景。

## 專案結構

```text
src/
  TaiwanNightMarketPinball/        Blazor WebAssembly 前端
  TaiwanNightMarketPinball.Game/   遊戲物理、規則與計分
tests/
  TaiwanNightMarketPinball.UnitTests/         xUnit 單元測試
  TaiwanNightMarketPinball.IntegrationTests/  Reqnroll BDD 整合測試
```

## 執行

需要 .NET 10 SDK。

```powershell
dotnet run --project .\src\TaiwanNightMarketPinball\TaiwanNightMarketPinball.csproj
```

啟動後依主控台顯示的網址開啟瀏覽器。

## 測試

```powershell
dotnet test .\TaiwanNightMarketPinball.sln
```

整合測試使用 Reqnroll，情境寫在：

```text
tests/TaiwanNightMarketPinball.IntegrationTests/Features/NightMarketPinball.feature
```

## 發布

```powershell
dotnet publish .\src\TaiwanNightMarketPinball\TaiwanNightMarketPinball.csproj -c Release
```

發布後的 `wwwroot` 是靜態網站，可以部署到 GitHub Pages 或其他靜態網站主機。
