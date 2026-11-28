# ShiroAutoTreasureMaps

手机低语：老实挖宝很枯燥吧！

基于 [XeldarAlz/FFXIV-AutoTreasureMaps](https://github.com/XeldarAlz/FFXIV-AutoTreasureMaps)（AGPL v3）魔改的 FFXIV Dalamud 插件（国服卫月），在自动挖宝的基础上增加了组队协作、自动打工、市场囤货、深层迷宫剧透等功能。

## 主要修改内容

- **组队挖宝**：主号购买地图、分享挖掘点坐标（vnavmesh 寻路开始后约 3 秒广播），队友可传送跟随；支持队伍 Portal 入场。
- **自动打工模式**：监听队友分享的坐标，解析 `Level` 表容差匹配（20m），赶往挖掘点只移动+战斗（不挖图、不碰宝箱/传送门/机关），复用正常寻宝的战斗激活与目标选择（`TreasureGuards.Survey()` / `IsHuntGuard` 野外守卫识别、`DungeonField.NearestEnemy` 地城索敌），打工日志单独成页。
- **打工 Roll 设置**：独立四档 roll 点选项，覆盖常规掉落 roll 设置。
- **市场板自动化**：自动购买启用的地图等级，跨世界（Universalis 查价 + Lifestream 传送）买最便宜服的图；「买图存入鸟包」把备用图存入陆行鸟鞍囊囤货（一轮最多 3 张：解读 1 + 鸟包 1 + 背包备用 1，UNIQUE 图按容器限购处理）；支持从鞍囊取回解读。
- **深层迷宫（G18 / Vault）剧透**：Oneiron 剧透文本解析，首拉免费 pull 的 `s1` 符号残差规则映射（索引 0–20、27–31）。
- **跑后行为**：结束后可返回旅店（当前所在世界的大公城市旅店，不再强制回所属服务器）、发送聊天命令、跨世界买图后回起始世界（`AutoReturnToWorld`）。
- **BossMod 集成**：地城战斗交给 BossMod；野外战斗目标限定为实际宝图守卫。
- **本地化**：9 种语言（de/en/es/fr/ja/pt/ru/tr/zh），运行时从插件目录 `Localization/` 加载。
- **UI**：基于 Glasswork 的自定义界面，寻宝/打工双页面、地图日志、打工日志、历史记录。

## 构建

- .NET SDK 风格 csproj（`Microsoft.NET.Sdk`），`net10.0-windows7.0`，`AppendTargetFrameworkToOutputPath=false`（输出平铺在 `bin\Release\`）。
- 依赖 dll 在 `libs/`（csproj `HintPath` 引用），Dalamud/Lumina/FFXIVClientStructs 等引用指向卫月开发目录。
- `dotnet build -c Release`，产物为 `bin\Release\ShiroAutoTreasureMaps.dll` + `ShiroAutoTreasureMaps.json`（插件 manifest）。

## 许可证

本项目基于 AGPL v3 许可证分发，详见 [LICENSE](LICENSE)。上游项目 XeldarAlz/FFXIV-AutoTreasureMaps 同样为 AGPL v3。
