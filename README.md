# OpenPCR

OpenPCR 是面向 PCR 的离线战斗推演引擎。调用方提供账号养成、编成、玩法场景和随机数种子，OpenPCR 按客户端的战斗逻辑逐帧推演，输出与客户端一致的战斗日志和结算结果。

当前行为参考为 `cn/12.6.1`。移植进行中，联调包使用 `2.0.0-wip.<时间戳>`。版本号与游戏版本的对应见 [版本](docs/versioning.md)。

## 准确度

下表记录 `cn/11.7.2` 的验证结果。OpenPCR 以真机客户端的实际战斗为基准，逐行比对战斗日志与随机数序列。

| 玩法 | 验证样本 | 结果 |
| --- | --- | --- |
| 训练场、公会战模拟战 | 133 场，共 237,319 行日志 | 全部一致 |
| 黎明界普通、困难关卡 | 317 场，涵盖 284 名角色、307 个 NPC 和 91 个遗物 | 308 场逐行一致；其余 9 场仅终局阶段若干行日志的帧号存在差异 |
| 黎明界 EX 挑战 | 93 场，包括多队接力，自第一队连续推演至最后一队 | 全部一致 |
| 竞技场、公主竞技场 | 2 次正式对战，共 4 局；原生日志 181 行、全开观察日志 8,340 行 | 开场属性与 RNG 探针、逐行日志、终局帧、HP／伤害和胜负一致 |

上述 9 场的差异仅限于帧号，日志内容、随机数序列和结算结果均一致。这几行日志的帧号取决于实机运行时的帧间隔，同一输入在实机上重复运行也可能得到不同的值；OpenPCR 以固定时钟运行，结果为其中一种确定的取值。

基于上述验证，OpenPCR 在绝大部分场景下与客户端一致，但尚不能保证在任何场景下都一致：验证样本之外的角色、技能与玩法组合仍可能存在差异。

给定相同的请求（含各局 seed）、资源、运行设置和时钟，战斗日志与数值结算可重复。竞技场结束时会恢复播种前的宿主随机数状态，因此逐字节比较完整结果还需保持该状态一致。推演结果的准确性以输入完整为前提：养成数据应取自服务器响应，游戏资源应与待复现的客户端属于同一版本。

## 功能范围

| 玩法 | 支持内容 |
| --- | --- |
| 公会战 | 正式战与模拟战；可指定周目和 BOSS 剩余 HP |
| 训练场 | 服务器下发的支援角色；BOSS 不死模式 |
| 黎明界 | 普通、困难关卡；至多三队的 EX 挑战；NPC、遗物与强化节点 |
| 竞技场／公主竞技场 | 正式对战的离线数值推演；单局或三局两胜，逐局输出日志、HP 与伤害 |

公会战和训练场支持战斗中切换 AUTO、切换 SET 和手动释放 UB；黎明界仅支持开场设置。

推演过程支持逐帧推进、保存检查点并从任意检查点分支，也可以逐个决定 UB 的释放时机，适用于搜索和比较操作方案。OpenPCR 可以作为 C# 库引用，也可以作为子进程通过 JSON Lines 协议调用。

竞技场使用[显式的双方阵容](docs/requests.md#竞技场)，不处理在线匹配、排名和奖励。多波次关卡、公会战支援角色以及战斗中的暂停、变速和撤退尚未支持。

## 快速开始

### 环境要求

- [global.json](global.json) 指定的 .NET SDK
- 对应版本的资源服务器地址、已缓存的资源包，或已准备好的 [masterdata 和 prefab 数据库](docs/resources.md)

提取器内置当前国服的表名和列名映射。项目不附带游戏数据库、资源包、账号数据或资源服务器地址。

### 步骤

1. 构建：

   ```bash
   dotnet build OpenPCR.slnx -c Release
   ```

2. 将下方地址换成资源服务器的 HTTPS 根地址，从同一份资源清单生成 masterdata 和 prefab 两个数据库。

   ```bash
   dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll \
     sync --with-masterdata --resources /data/openpcr-resources --version 202612302145 \
     --server https://resources.example.invalid
   ```

3. 使用配套资源运行训练场示例。

   ```bash
   dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll run \
     --resources /data/openpcr-resources --request examples/battles/trial.json --max-engine-frames 20000
   ```

完整步骤及结果说明见 [入门](docs/getting-started.md)。

## 文档

| 文档 | 内容 |
| --- | --- |
| [文档首页](docs/README.md) | 全部文档的索引 |
| [入门](docs/getting-started.md) | 构建、资源准备与首次运行 |
| [嵌入使用](docs/embedding.md) | 作为 C# 库或子进程调用 |
| [开发指南](docs/development.md) | 项目结构、测试与提交规范 |

使用 Agent 修改本项目前，请阅读 [AGENTS.md](AGENTS.md)。

## 许可与项目关系

本项目采用 [PolyForm Noncommercial License 1.0.0](LICENSE)（SPDX：`PolyForm-Noncommercial-1.0.0`）。在许可证允许的非商业目的范围内，可使用、修改和分发本项目；具体条件以许可证原文为准。第三方内容保留其原有条款，详见 [许可说明](docs/licensing.md)。

OpenPCR 是独立、非官方的研究项目，与研究对象的开发者、发行商及运营方无官方关联。完整声明见 [NOTICE.md](NOTICE.md)。
