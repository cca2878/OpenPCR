# 入门

本页从零开始走到第一场战斗的结果。命令在仓库根目录执行，示例使用资源版本 `202611101034`，资源根放在 `/data/openpcr-resources`。

## 1. 构建

需要 [global.json](../global.json) 指定的 .NET SDK，构建过程不需要游戏数据。

```bash
dotnet build OpenPCR.slnx -c Release
```

三个命令行工具的输出位置：

```bash
runner()    { dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll "$@"; }
editor()    { dotnet tools/OpenPCR.BattleEditor/bin/Release/net10.0/OpenPCR.BattleEditor.dll "$@"; }
extractor() { dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll "$@"; }
```

在当前 shell 中定义这三个函数后，下文直接使用 `runner`、`editor`、`extractor`。每个工具都支持 `--help`。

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
editor catalog --resources /data/openpcr-resources --master-version 202611101034 --kind units --limit 3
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
  "Completed": true,
  "Battles": [{
    "Battle": { "Result": "LOSE", "TimeRemaining": 71.2, "Units": [ /* 各单位终态 */ ] },
    "Settlement": { "TotalDamage": 6319, "Damage": [ /* 各角色伤害 */ ] }
  }]
}
```

各字段见 [战斗结果](results.md)。退出码 0 表示完成，1 表示请求或资源有误（stderr 说明原因），3 表示某场用完了帧预算。

## 4. 换成自己的数据

最快的方式是用 BattleEditor 的预设生成请求，再修改养成和场景：

```bash
editor create --resources /data/openpcr-resources --master-version 202611101034 \
  --preset trial-basic --units 100101,100201 --battle-id 1092 --phase 1 --order 2 \
  --output /tmp/battle.json
editor unit-edit --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --id 100101 --level 100 --rarity 5 --rank 25 --equipment all
runner run --resources /data/openpcr-resources --request /tmp/battle.json --max-engine-frames 20000
```

要复现自己账号的真实战斗，养成数据应直接取自服务器响应：`Player` 段沿用 `load/index` 的字段名，把响应中的对应字段放进去，再补上由调用方得出的 `Releases` 开关。字段来源见 [战斗请求](requests.md)，黎明界见 [黎明界](labyrinth.md)。

## 5. 下一步

搜索出刀轴、批量评估编成等用法需要在程序里控制推演过程，见 [嵌入使用](embedding.md)。
