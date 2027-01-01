# OpenPCR.Host 2.0.0 版本说明

2.0.0 的游戏目标为国服 12.6.1。复现 11.7.2 时请保留 1.x 程序与同版资源。请求仍支持 `openpcr-battle/v2` 和 `openpcr-battle/v3`，请求版本与程序主版本分别管理。

## 升级顺序

1. 整套更换程序集，重新编译 C# 调用方。使用子进程时，重启 Worker，通过 `version` 核对 `gameTarget`。不要跨进程复用准备结果或检查点。
2. 用新版 [PrefabExtractor](tools/prefab-extractor.md) 准备同一资源版本的 masterdata 和 prefab。用 `status --with-masterdata` 检查部署。原有 schema 12 库若含过期特效组件，用同版本的 `sync` 补齐。仓库示例使用 `202612302145`。
3. 按实际账号和设备填写下表输入，更新 `MasterVersion`。使用 [Runner](tools/runner.md) 的 `validate` 检查资源与请求，再用 `run` 比较日志和结算。需要 v3 文件时可用 `upgrade` 转换已有 v2 请求。

## 影响回放的输入

下表中的路径以 v2 根对象或 v3 的 `Scenario` 为起点。完整定义见 [Releases](requests.md#releases) 和 [Settings](requests.md#settings)。

| 字段 | 取值及迁移影响 |
| --- | --- |
| `Player.Releases.ConnectRankForClanBattle` | 缺省为 true，公会战和训练场的自有角色保留原等级。1.x 固定按队伍等级封顶，复现开放前的战斗时须填 false。服务器导入按 `crcb` 与服务器时间判断。角色自身的 Connect Rank 是独立概念。 |
| `Player.Releases.UnitRoleMixedDamageUp` | 省略或填 false，物理和魔法的职能增伤分别计算。当前不支持合并为全伤害提升，true 在建场前拒绝。 |
| `Settings.UbSkipMode` | 开启后，己方 UB 黑幕内一次宿主更新可推进多个战斗帧。默认关闭。 |
| `Settings.PlayUbCutIn` | 独立控制己方 UB 影片。允许播放时可提前选择黑幕目标，影响随机数的消耗时点。默认关闭。 |
| `Settings.TalentFormationBonusConfirm` | 属性编成加成演出偏好。0 每次播放，1 关闭，2 每日一次。缺省关闭。每日一次还需给出开场的 `TalentFormationBonusFirst`。 |

三个退役的 JSON 键 `ChangeRarity`、`SkillLevelSync`、`SlipDamageLogBarrier` 在读取时忽略，写出时省略。五星角色的战斗星级和会战技能同步直接按新版规则处理。对数盾继续使用显式系数与阈值。其它未知开关仍会被拒绝。

## C# 接口

| 1.x 调用 | 2.0.0 写法 |
| --- | --- |
| `BattleReleases` 构造时传入旧开关 | 构造时仅传 `KnightEnhance`。需要时通过初始化器指定两个新属性。 |
| 向 `BattleSimulator.OpenGrowth` 传入开放条件 | 改用无参数的 `OpenGrowth()`。 |
| 在 `GrowthInputs` 传改星、技能同步开关 | 移除这两个参数。直接构造养成输入时，会战限级规则由 `ConnectRankForClanBattle` 指定，缺省为 true。 |
| 为 `BattleEnvironment` 传入对数盾开放时间 | 删除 `SlipDamageLogBarrierReleaseUnixTime` 参数。 |
| 将 `ServerAccount.ServerTime` 作为必有值使用 | 类型为 `long?`。导入账号时可显式提供服务器 Unix 秒。若下发了正的 `crcb`，则必须能取得服务器时间。 |

## 行为与验证范围

新版支持动作 132 的超越伤害，更新了伤害与命中、负面效果计数、自动复活等待、召唤技能、特效预热和黎明界 EX 交接。数值结果与 1.x 可能不同。技能资源读取 20 个动作槽，当选中技能实际使用第 11～20 槽时，准备阶段会报错。当前不支持非零 Connect Rank、专武特化或遗物重复触发。[黎明界 NPC](labyrinth.md) 可保留实际等级 0 对应的初始上限 3。

本版覆盖 5,669 项源码审阅记录，2,604 项直接对照 12.6.1，3,065 项经版本间等价比对延续。真机验证按实际执行场次统计，详情见[准确度](../README.md#准确度)。
