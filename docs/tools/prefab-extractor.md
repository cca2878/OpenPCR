# Prefab 数据库提取器

PrefabExtractor 从客户端资源包生成并更新 OpenPCR 读取的 `<resources>/prefab_<版本>.db`。它用 [AssetsTools.NET](https://github.com/nesrak1/AssetsTools.NET) 读取 Unity 资源包，不需要 Unity 或其它运行环境。

下文的 `extractor` 指 `dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll`，定义方法见 [入门](../getting-started.md#1-构建)。

## 同步部署

```bash
extractor sync --resources /data/openpcr-resources --version 202611101034 \
  --server https://resources.example.invalid
extractor status --resources /data/openpcr-resources --version 202611101034
```

`sync` 把资源根下的 prefab 库带到指定的资源版本：

- 库不存在时新建。
- 库已存在时，只重新提取 bundle 有变化的部分，并删除该版本不再提供的部分。
- schema 11 的库在同一次运行里升级到当前的 schema 12。
- `--rebuild` 从空库重建。

运行失败时原库保持不变。完整同步成功后，资源版本写入库中。

| 选项 | 说明 |
| --- | --- |
| `--resources ROOT` | 资源根目录，与 Runner 的同名选项相同，见 [资源准备](../resources.md) |
| `--version VERSION` | 资源版本号，由调用者指定；工具不查询线上最新版 |
| `--server HTTPS_URL` | 资源服务器地址，没有预设值；省略时不联网 |
| `--cache DIR` | manifest 与 bundle 的缓存目录，默认 `ROOT/cache` |
| `--jobs N` | 并行解析任务数，1–64，默认取处理器数且不超过 8 |
| `--rebuild` | 从空库重建全部数据源 |

该版本的 manifest 保存为 `CACHE/manifest_<VERSION>.db`，运行中读取的 bundle 保存在 `CACHE/bundles/`。每次读取都按 manifest 核对大小和 MD5；缓存中不符的文件在指定了 `--server` 时重新下载，否则报错。缓存齐全时可以省略 `--server` 离线运行。同步完成后缓存可以删除，下次同步只下载有变化的 bundle。

`status` 显示库的路径、schema、Unity 版本、已记录的资源版本和各数据源的键数。三个版本匹配时退出码为 0。它不逐条检查[旧库](#旧库)中的单位数据格式。

退出码：0 成功，1 运行失败，2 命令行无效。`--help` 列出全部命令。

以 202611101034 为例，完整建库读取约 9500 个 bundle（约 1.6 GB），生成约 230 MB 的库。

## 维护命令

| 命令 | 用途 |
| --- | --- |
| `sync ... --manifest FILE` | 用已有的 manifest 数据库代替 `--version` |
| `sync ... --bundles DIR` | 用指定的 bundle 目录代替 `CACHE/bundles` |
| `sync ... --source SOURCE ...` | 只同步指定的数据源 |
| `extract --resources ROOT (--version VERSION \| --manifest FILE) --source SOURCE ... [--keys KEY ...]` | 无论 bundle 是否变化，重新提取指定数据源，或某一数据源的指定键 |
| `compare REFERENCE CANDIDATE` | 按内容比较两个 prefab 库，一致时退出码为 0 |
| `sources` | 列出数据源及各自写入的表 |

`extract` 同样接受 `--server`、`--cache`、`--bundles` 和 `--jobs`。只同步部分数据源或执行 `extract` 时，库中记录的资源版本仅在与所用 manifest 的版本相同时保留，否则清除。

数据源共 10 类，`sources` 命令列出每类写入的表。`--keys` 的取值随数据源而定：`unit_prefab` 用 prefab ID，`equipment_skill` 用技能 ID，`unit_spine` 和 `mode_spine` 用皮肤 ID（暗影资源加前缀 `shadow_`），效果类用带 `a/` 前缀的资源包名。

```bash
extractor extract --resources /data/openpcr-resources --version 202611101034 \
  --source unit_prefab --keys 100101 103301
```

## 旧库

从旧目录迁移时，先确认数据库的资源版本。把配套的两个文件分别放到资源根下的 `masterdata_<版本>.db` 和 `prefab_<版本>.db`，再按下列步骤更新 prefab 库。

- schema 10 及更早的库用 `sync --rebuild` 重建。
- schema 11 的库用 `sync` 升级到 schema 12。升级保留原有的单位数据，未变化的 bundle 会跳过提取。

当前 Host 要求 `UnitPrefab.format_version` 为 2。若从旧版升级后仍有格式 1 的数据，即使 `status` 通过，运行时也会报 `Unsupported UnitPrefab payload format_version`。用同版本的 manifest 和 bundle 重新提取全部单位即可。缓存齐全时可省略 `--server`。

```bash
extractor extract --resources /data/openpcr-resources --version 202611101034 \
  --source unit_prefab --server https://resources.example.invalid
```
