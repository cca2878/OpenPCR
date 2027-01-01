# OpenPCR

OpenPCR 是面向 PCR 的离线战斗推演引擎。调用方提供养成数据、编成、场景和随机数种子。引擎逐帧推演，输出战斗日志和结算结果。

当前行为参考为 `cn/12.6.1`。从 1.x 升级请先读 [2.0.0 版本说明](docs/upgrade-2.md)，核对资源格式、会战限级和 UB 设置。

## 准确度

在国服 12.6.1、资源 `202612311512` 下，Release 和 ReleaseOptimized 分别回放了 79 组真机输入，实际执行 144 场。两种构建的开场、终局、结算、按配置生成的日志和全量日志均与采集结果一致。全量日志每行核对 8 个战内随机数探针值，合计 1,932,808 个值。

| 玩法 | 场次 | 配置日志行数 | 全量日志行数 |
| --- | ---: | ---: | ---: |
| 公会战模拟战 | 14 | 19,265 | 19,265 |
| 训练场 | 16 | 38,474 | 38,521 |
| 竞技场 | 4 | 4,095 | 4,095 |
| 公主竞技场 | 58 | 73,018 | 73,018 |
| 黎明界普通 | 4 | 11,079 | 11,079 |
| 黎明界困难 | 7 | 17,086 | 17,086 |
| 黎明界 EX | 41 | 78,537 | 78,537 |
| **合计** | **144** | **241,554** | **241,601** |

首批回放补入了会战限级开放条件和 UB 影片偏好。选取其中 24 场在真机上重新记录这两项及属性编成加成演出偏好，直接使用记录值回放，41,457 行全量日志和 331,656 个随机数探针值均一致。这 24 场只计一次。以上结果限于已覆盖的输入组合。

复现一场战斗需要配套资源和完整输入。比较包含 `RandomState` 的[完整结果](docs/results.md#确定性)时，还要保持播种前的宿主随机数状态相同。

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
     sync --with-masterdata --resources /data/openpcr-resources --version 202612311512 \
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
| [2.0.0 版本说明](docs/upgrade-2.md) | 从 1.x 升级、资源格式和请求兼容性 |
| [入门](docs/getting-started.md) | 构建、资源准备与首次运行 |
| [嵌入使用](docs/embedding.md) | 作为 C# 库或子进程调用 |
| [开发指南](docs/development.md) | 项目结构、测试与提交规范 |

使用 Agent 修改本项目前，请阅读 [AGENTS.md](AGENTS.md)。

## 许可与项目关系

本项目采用 [PolyForm Noncommercial License 1.0.0](LICENSE)（SPDX：`PolyForm-Noncommercial-1.0.0`）。在许可证允许的非商业目的范围内，可使用、修改和分发本项目；具体条件以许可证原文为准。第三方内容保留其原有条款，详见 [许可说明](docs/licensing.md)。

OpenPCR 是独立、非官方的研究项目，与研究对象的开发者、发行商及运营方无官方关联。完整声明见 [NOTICE.md](NOTICE.md)。
