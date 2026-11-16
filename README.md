# OpenPCR

OpenPCR 是公主连结（简体中文服 11.7.2）的离线战斗推演引擎。给定账号养成、编成、玩法场景和 seed，它按客户端的战斗逻辑逐帧推演，得到与客户端相同的战斗日志和结算。

## 准确度

以真机客户端实际打出的战斗为基准，逐行比对战斗日志和随机数：

| 玩法 | 比对范围 | 结果 |
| --- | --- | --- |
| 训练场、公会战模拟战 | 133 场，237,319 行日志 | 全部一致 |
| 黎明界普通／困难关卡 | 317 场，覆盖 284 名角色、307 个 NPC、91 个遗物 | 308 场逐行一致；9 场仅终局几行日志的帧号不同，内容、随机数和结算一致 |
| 黎明界 EX 整场挑战 | 93 场（含多队接力），从第一队连续推演到最后一队 | 全部一致 |

那 9 场的终局日志帧号由实机当时的帧时间决定，同一输入在实机上两次运行也可能不同；OpenPCR 按固定时钟运行，取其中确定的一种。

相同的请求、资源和 seed 每次产生逐字节相同的结果。推演准确的前提是输入完整（养成数据取自服务器响应）、资源与要复现的客户端属于同一版本。

## 支持范围

| 玩法 | 说明 |
| --- | --- |
| 公会战 | 正式战与模拟战，可指定周目和 BOSS 剩余 HP |
| 训练场 | 可带服务器下发的支援角色，可开启 BOSS 不死 |
| 黎明界 | 普通／困难关卡单场；EX 至多三队的整场挑战；NPC、遗物、强化节点 |

公会战和训练场支持战斗中切换 AUTO、切换 SET 和手动放 UB；黎明界只有开场设置。不支持竞技场、公主竞技场、多波次关卡、公会战借人，以及战斗中暂停、变速和撤退。

推演过程可以逐帧推进、保存检查点并从任意检查点分支，也可以逐个决定 UB 的释放时机，适合用来搜索出刀轴。

## 快速开始

需要 [global.json](global.json) 指定的 .NET SDK。

```bash
dotnet build OpenPCR.slnx -c Release

# 生成 prefab 库（资源服务器地址由使用者提供）
dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll \
  sync --resources /data/openpcr-resources --version 202611101034 --server https://<资源服务器>

# 放入同版本、表名已还原的 masterdata：/data/openpcr-resources/masterdata/202611101034_unhashed.db

dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll run \
  --resources /data/openpcr-resources --request examples/battles/trial.json --max-engine-frames 20000
```

完整步骤见 [入门](docs/getting-started.md)。项目不附带游戏资源和账号数据。

## 文档

从 [文档首页](docs/README.md) 开始。参与开发见 [开发指南](docs/development.md)；用 Agent 修改项目前请阅读 [AGENTS.md](AGENTS.md)。

## 许可与项目关系

本项目采用 [PolyForm Noncommercial License 1.0.0](LICENSE)（SPDX：`PolyForm-Noncommercial-1.0.0`）。在许可证允许的非商业目的范围内，可使用、修改和分发本项目；具体条件以许可证原文为准。第三方内容保留其原有条款，详见 [许可说明](docs/licensing.md)。

OpenPCR 是独立、非官方的研究项目，与研究对象的开发者、发行商及运营方无官方关联。完整声明见 [NOTICE.md](NOTICE.md)。
