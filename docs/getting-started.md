# 入门

本页从零开始走到第一场战斗的结果。命令在仓库根目录执行，示例使用资源版本 `202611101034`，资源根放在 `/data/openpcr-resources`。

## 1. 构建

需要 [global.json](../global.json) 指定的 .NET SDK，构建过程不需要游戏数据。

```bash
dotnet build OpenPCR.slnx -c Release
```

两个命令行工具的输出位置：

```bash
runner()    { dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll "$@"; }
extractor() { dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll "$@"; }
```

在当前 shell 中定义这两个函数后，下文直接使用 `runner`、`extractor`。两个工具都支持 `--help`。

## 2. 准备资源

资源根需要两个数据库，详细要求见 [资源准备](resources.md)。

**prefab 库**：从客户端资源包提取。资源服务器地址由使用者提供。

```bash
extractor sync --resources /data/openpcr-resources --version 202611101034 \
  --server https://<资源服务器>
```

首次运行下载约 1.6 GB 资源包，生成约 230 MB 的数据库。

**masterdata**：放入同一版本、表名已还原的 SQLite 数据库（与 `prefab_202611101034.db` 同目录）。

```text
/data/openpcr-resources/masterdata_202611101034.db
```

检查部署：

```bash
extractor status --resources /data/openpcr-resources --version 202611101034
runner validate --resources /data/openpcr-resources --request examples/battles/trial.json
```

## 3. 运行示例

[examples/battles](../examples/battles/) 里的请求都使用 `202611101034`。

```bash
runner run --resources /data/openpcr-resources --request examples/battles/trial.json \
  --max-engine-frames 20000 --csv-dir /tmp/openpcr-logs > /tmp/result.json
```

stderr 每 60 帧输出一行进度，stdout 是结果 JSON，`--csv-dir` 把每场的战斗日志另存为 `battle-<序号>.csv`。结果中最常看的部分：

```jsonc
{
  "Schema": "openpcr-battle-result/v3",
  "Mode": "ClanTrial",
  "Status": "Completed",
  "Battles": [{
    "Battle": { "Result": "LOSE", "TimeRemaining": 71.195984, "Units": [ /* 各单位终态 */ ] },
    "Settlement": { "Kind": "ClanBattle", "TotalDamage": 6319, "Damage": [ /* 各角色伤害 */ ] }
  }]
}
```

各字段见 [战斗结果](results.md)。退出码 0 表示完成，1 表示请求或资源有误（stderr 说明原因），3 表示某场用完了帧预算。Runner 的全部命令见 [Runner](tools/runner.md)。

## 4. 换成自己的数据

请求是 C# 请求类型的 JSON。复制一份示例，修改 `Scenario` 里的角色、编成和场景，先检查再运行：

```bash
cp examples/battles/trial.json /tmp/battle.json
# 编辑 /tmp/battle.json：Scenario.Battle.Party.Slots 中的角色、Scenario 的 ClanBattleId、Phase、OrderNum（期次、阶段和 BOSS）等
runner validate --resources /data/openpcr-resources --request /tmp/battle.json
runner run --resources /data/openpcr-resources --request /tmp/battle.json --max-engine-frames 20000
```

字段见 [战斗请求](requests.md#v3)。不需要具体练度时，角色可以写成声明：等级、星级、Rank、装备等字段写 `"Max"`，技能改写 `"SkillLevels": { "UnionBurst": "Max" }`，取部署资源下的最大值；也可以只把某一槽的某个成员写成 `"Max"`，见 [声明](requests.md#声明)；`runner resolve` 输出展开后的请求。在 C# 中可以直接构造同样的对象，见 [嵌入使用](embedding.md)。

要复现自己账号的真实战斗，养成数据应直接取自服务器响应：`runner import account` 从 `load/index` 和 `home/index` 生成 `Player` 和持有角色，黎明界、竞技场对手和训练场支援也有对应的种类，见 [Runner](tools/runner.md#import)。

## 5. 下一步

搜索出刀轴、批量评估编成等用法需要在程序里控制推演过程，见 [嵌入使用](embedding.md)。
