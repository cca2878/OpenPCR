# 资源数据库提取器

PrefabExtractor 从客户端资源包生成 `masterdata_<版本>.db` 和 `prefab_<版本>.db`。它用 [AssetsTools.NET](https://github.com/nesrak1/AssetsTools.NET) 读取 Unity 资源包，不需要 Unity 或其它运行环境。

下文的 `extractor` 指 `dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll`，定义方法见 [入门](../getting-started.md#1-构建)。

## 同步部署

```bash
extractor sync --with-masterdata --resources /data/openpcr-resources --version 202612302145 \
  --server https://resources.example.invalid
extractor status --with-masterdata --resources /data/openpcr-resources --version 202612302145
```

`sync` 默认只更新 prefab 库。加上 `--with-masterdata` 时，工具用同一版本的 manifest 同步两份库。prefab 的更新规则如下。

- 库不存在时新建。
- 库已存在时，更新 bundle 有变化或提取格式已过期的部分，并删除该版本不再提供的部分。
- schema 11 的库在同一次运行里升级到当前的 schema 12。
- `--rebuild` 从空库重建。

完整同步成功后，资源版本写入 prefab 库。联合同步先在目标目录准备并校验两份候选文件，再逐个替换。替换 prefab 失败时回退刚写入的 masterdata。两次文件替换之间没有跨文件事务，同步期间请勿并发读写这套部署。

| 选项 | 说明 |
| --- | --- |
| `--resources ROOT` | 资源根目录，与 Runner 的同名选项相同，见 [资源准备](../resources.md) |
| `--version VERSION` | 资源版本号，由调用者指定；工具不查询线上最新版 |
| `--server HTTPS_URL` | 资源服务器地址，没有预设值；省略时不联网 |
| `--cache DIR` | manifest 与 bundle 的缓存目录，默认 `ROOT/cache` |
| `--jobs N` | 并行解析任务数，1–64，默认取处理器数且不超过 8 |
| `--with-masterdata` | 完整 `sync` 同时准备主库，`status` 同时检查主库。不能与 `--source` 同用 |
| `--rebuild` | 重新生成所选库。`sync --with-masterdata --rebuild` 会重建两份库 |
| `--rainbow FILE` | 仅供 `masterdata` 和 `sync --with-masterdata` 使用，指定一份完整的替代映射 |

该版本的 manifest 保存为 `CACHE/manifest_<VERSION>.db`，运行中读取的 bundle 保存在 `CACHE/bundles/`。每次读取都按 manifest 核对大小和 MD5；缓存中不符的文件在指定了 `--server` 时重新下载，否则报错。缓存齐全时可以省略 `--server` 离线运行。同步完成后缓存可以删除，下次同步只下载有变化的 bundle。

`status` 显示库的路径、schema、Unity 版本、已记录的资源版本和各数据源的键数。三个版本匹配且没有过期的特效组件时退出码为 0。它不逐条检查[旧库](#旧库)中的单位数据格式。

退出码：0 成功，1 运行失败，2 命令行无效。`--help` 列出全部命令。

以 `202612302145` 为例，完整部署涉及约 1 万个 bundle（约 1.77 GB）。主库约 45 MB，prefab 库约 244 MB。

## 单独准备 masterdata

```bash
extractor masterdata --resources /data/openpcr-resources --version 202612302145 \
  --server https://resources.example.invalid
```

需要十二位资源版本号。工具读取 `masterdata_master.unity3d` 中唯一的 TextAsset，修改临时 SQLite 文件的表、列和索引名称，重建统计信息并执行 `PRAGMA integrity_check`。已有库通过检查后直接复用。若已有文件损坏或需要应用新映射，核对版本并备份后，显式传入 `--rebuild`。单独生成 masterdata 不读取或修改 prefab 库。

`status --with-masterdata` 和建库使用相同的主库检查。工具按当前内置映射检查战斗和养成表的具名列，包括骑士与队伍技能强化、黎明界 NPC 配方及 Connect Rank 档位。备用敌人表只需提供相应的查询键。缺表、缺列、名称冲突或数据库损坏时检查失败。剩余的哈希表名、列名原样保留并输出数量。通过检查后仍可用 `runner validate` 检查具体场景。

## Rainbow 映射

提取器内置一份[国服 12.6.1 映射](../../tools/OpenPCR.PrefabExtractor/rainbow.json)，随工具版本整体更新。这份映射由客户端结构提取，表名和列名采用 [cc004/autopcr](https://github.com/cc004/autopcr/blob/main/autopcr/db/dbmgr.py) 的命名。只有提取器需要这份映射。若要复现旧版本的结果，请保留当时的程序及两份数据库。

映射为 UTF-8 JSON 对象。每个表键由 `v1_` 和 64 个小写十六进制字符组成。表内 `--table_name` 给出明文表名，其余键为 64 个小写十六进制字符组成的列摘要，值为明文列名。键的顺序不影响匹配。明文标识符使用英文字母、数字和下划线，首字符不能是数字。外部文件替代内置映射，不叠加。若多个表哈希对应同一明文表名，当前数据库中最多只能命中一个。

```bash
extractor masterdata --resources /data/openpcr-resources --version 202612302145 \
  --rainbow ./rainbow.json --rebuild --server https://resources.example.invalid
```

## 维护命令

| 命令 | 用途 |
| --- | --- |
| `sync` 或 `masterdata` 加 `--manifest FILE` | 用已有的 manifest 数据库代替 `--version` |
| `sync` 或 `masterdata` 加 `--bundles DIR` | 用指定的 bundle 目录代替 `CACHE/bundles` |
| `sync ... --source SOURCE ...` | 只同步指定的数据源 |
| `extract --resources ROOT (--version VERSION \| --manifest FILE) --source SOURCE ... [--keys KEY ...]` | 无论 bundle 是否变化，重新提取指定数据源，或某一数据源的指定键 |
| `compare REFERENCE CANDIDATE` | 按内容比较两个 prefab 库，一致时退出码为 0 |
| `sources` | 列出数据源及各自写入的表 |

`extract` 同样接受 `--server`、`--cache`、`--bundles` 和 `--jobs`。只同步部分数据源或执行 `extract` 时，库中记录的资源版本仅在与所用 manifest 的版本相同时保留，否则清除。

数据源共 10 类，`sources` 命令列出每类写入的表。`--keys` 的取值随数据源而定：`unit_prefab` 用 prefab ID，`equipment_skill` 用技能 ID，`unit_spine` 和 `mode_spine` 用皮肤 ID（暗影资源加前缀 `shadow_`），效果类用带 `a/` 前缀的资源包名。

```bash
extractor extract --resources /data/openpcr-resources --version 202612302145 \
  --source unit_prefab --keys 100101 103301
```

## 旧库

从旧目录迁移时，先确认数据库的资源版本。把配套的两个文件分别放到资源根下的 `masterdata_<版本>.db` 和 `prefab_<版本>.db`，再按下列步骤更新 prefab 库。

- schema 10 及更早的库用 `sync --rebuild` 重建。
- schema 11 的库用 `sync` 升级到 schema 12。升级保留原有的单位数据。

Host 从 `EffectComponent.format_version = 2` 读取特效根节点的 UB 跳过例外标记和蒙皮网格查询结果。后者决定技能初始化时哪些特效先进入对象池。SQLite schema 仍是 12。旧版提取器写出的格式 1 缺少这两个字段，`status` 会提示重新同步。用同一资源版本运行 `sync` 即可，提取器会重读含旧格式记录的 `skill_effect` 资源包，即使其 MD5 没有变化。

当前 Host 要求 `UnitPrefab.format_version` 为 2。若从旧版升级后仍有格式 1 的数据，即使 `status` 通过，运行时也会报 `Unsupported UnitPrefab payload format_version`。用同版本的 manifest 和 bundle 重新提取全部单位即可。缓存齐全时可省略 `--server`。

```bash
extractor extract --resources /data/openpcr-resources --version 202612302145 \
  --source unit_prefab --server https://resources.example.invalid
```
