# AutoHook（繁中服移植版）

釣魚時自動提鉤，可以依魚餌、魚種和咬鉤強度設定不同的做法。

這是 [PunishXIV/AutoHook](https://github.com/PunishXIV/AutoHook) 的非官方移植版，供繁體中文版 FFXIV 使用。所有插件的安裝方式和說明請看[插件總覽](https://github.com/lilasrepo/DalamudPlugins#readme)。

## 功能

- 依魚餌與魚種設定提鉤方式
- 自動拋竿、以小釣大、使用技能
- 刺魚輔助
- 可匯入別人分享的預設

## 安裝

1. 在遊戲內輸入 `/xlsettings`，切到「實驗性功能」分頁。
2. 在「自訂插件存放庫」貼上下面的網址，按 **+**，再儲存。

   ```
   https://raw.githubusercontent.com/lilasrepo/DalamudPlugins/main/pluginmaster.json
   ```

3. 輸入 `/xlplugins`，搜尋 **AutoHook** 並安裝。

## 使用方式

輸入 `/autohook` 開啟設定，建立或匯入預設後開始釣魚。

| 指令 | 說明 |
|---|---|
| `/autohook` | 開啟設定 |
| `/ahstart` | 用目前的預設開始釣魚 |
| `/ahon` | 啟用自動提鉤 |
| `/ahoff` | 停用自動提鉤 |
| `/ahtg` | 切換啟用或停用 |
| `/ahpreset <名稱>` | 切換預設 |
| `/bait <名稱或 ID>` | 更換魚餌 |

## 繁中版差異

- 介面語言要在插件自己的設定裡選，不會跟著 Dalamud 切換：選「zh-Hant」。

## 問題回報

請到 [DalamudPlugins 的 Issues](https://github.com/lilasrepo/DalamudPlugins/issues) 回報，**不要回報給原作者**。

## 原作者與授權

- 原作者：Det
- 原始 repo：[PunishXIV/AutoHook](https://github.com/PunishXIV/AutoHook)
- 授權依原始 repo 為準，著作權屬於原作者。
- 使用第三方插件可能違反遊戲規範，請自行評估並承擔風險。

---

**English**: Unofficial port of [PunishXIV/AutoHook](https://github.com/PunishXIV/AutoHook) for the Traditional Chinese FFXIV client. All original work belongs to its authors. Please report problems with this port [here](https://github.com/lilasrepo/DalamudPlugins/issues), not to the original authors.
