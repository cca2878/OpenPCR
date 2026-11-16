# Prefab 数据库提取器

PrefabExtractor 生成并更新 Host 读取的 `<resources>/prefab/unit_prefab_native.sqlite3`。工具用 AssetsTools.NET 读取 Unity bundle 内嵌的 type tree，可独立运行，无需 Python、Engine 或 Unity 运行环境。

```bash
dotnet build tools/OpenPCR.PrefabExtractor -c Release -p:OpenPcrAuditMode=Public
# 可选：在当前 Bash 会话中为下文命令定义短名称。
extractor() { dotnet tools/OpenPCR.PrefabExtractor/bin/Release/net10.0/OpenPCR.PrefabExtractor.dll "$@"; }
```

下文以 `extractor` 代指该程序，在仓库根目录执行。

## 同步部署

```bash
extractor sync --resources /data/openpcr-resources --version 202611101034 \
  --server https://resources.example.invalid
extractor status --resources /data/openpcr-resources
```

`sync` 把资源根下的 prefab 库带到指定的资源版本：

- 库不存在时新建。
- 库已存在时，只重新提取 bundle 有变化的部分，并删除该版本不再提供的部分。
- schema 10 的旧库在同一次运行里升级到当前 schema。
- `--rebuild` 从空库重建。

运行失败时原库保持不变。完整同步成功后，资源版本写入库中。

| 选项 | 说明 |
| --- | --- |
| `--resources ROOT` | 资源根目录，与 Runner、BattleEditor 的同名选项相同 |
| `--version VERSION` | 资源版本号，由调用者指定；工具不查询线上最新版 |
| `--server HTTPS_URL` | 资源服务器地址，没有预设值；省略时不联网 |
| `--cache DIR` | manifest 与 bundle 的缓存目录，默认 `ROOT/cache` |
| `--jobs N` | 并行解析任务数，1–64，默认取处理器数且不超过 8 |
| `--rebuild` | 从空库重建全部数据源 |

该版本的 manifest 保存为 `CACHE/manifest_<VERSION>.db`，运行中读取的 bundle 保存在 `CACHE/bundles/`。每次读取都按 manifest 核对大小和 MD5；缓存中不符的文件在指定了 `--server` 时重新下载，否则报错。缓存齐全时可以省略 `--server` 离线运行。同步完成后缓存可以删除，下次同步只下载有变化的 bundle。

`status` 显示库的路径、schema、Unity 版本、已记录的资源版本和各数据源的键数。当前构建可以使用该库时退出码为 0，否则为 1 并说明应执行 `sync` 还是 `sync --rebuild`。

退出码：0 成功，1 运行失败，2 命令行无效。`--help` 列出全部命令。

以 202611101034 为例，完整建库读取约 9500 个 bundle（约 1.6 GB），生成约 250 MB 的库。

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

数据源共 11 类，完整同步按依赖顺序处理：

| Source | 输入与产物 |
| --- | --- |
| `unit_prefab` | 单位组件 → `prefab_tree` protobuf |
| `spine` | CYSP 骨架 → 骨骼、包围盒、顶点、原始 setup |
| `unit_spine` | SD_NORMAL／SD_SHADOW SkeletonDataAsset 与混合配置 |
| `mode_spine` | SD_MODE_CHANGE 动画、姿态、setup、混合配置 |
| `skill_spine` | SKILL_EFFECT 动画、时间线身份、混合配置 |
| `firearm` | `prefab_tree` 中单位包及依赖包 → 弹体组件 |
| `battle_manager` | BattleManager 标量、父 Transform 链、共用 Spine Transform |
| `cysp` | battle/common_battle 动画时长、原始时间线、damage 事件 |
| `circle_effect` | 环形效果参数与有序子节点 |
| `skill_effect` | 效果组件、粒子、倒计时、tweener、bundle/container 身份 |
| `equipment_skill` | EX 装备技能 ExSkillScriptable → `equipment_skill` |

`--keys` 的取值随数据源而定：`unit_prefab`／`firearm` 使用 prefab ID，`equipment_skill` 使用技能 ID，Spine 类使用对应资源键，效果类使用带 `a/` 前缀的 bundle 名。`unit_spine` 的普通资源键为皮肤 ID（如 `106361`），暗影资源键为 `shadow_` 加皮肤 ID（如 `shadow_106361`），分别读取 `spine_sdnormal_106361.unity3d` 和 `spine_sdshadow_106361.unity3d`，保留在同一表的独立 bundle 行；不能用普通资源代替缺失的暗影资源。`firearm` 从库中的 `prefab_tree` 选键，所以新库需要先有单位树。

```bash
extractor extract --resources /data/openpcr-resources --version 202611101034 \
  --source unit_prefab --keys 100101 103301
```

每次运行先通过 SQLite backup 把已有库复制到临时库，在临时库中替换成功解析的键对应的数据；解析结果为零行时，也清除该键的旧数据。缺包、摘要不符、解析失败、重复主键、缺少序列化字段或不支持的外部粒子／tweener 引用，都会使本次运行以非零退出码结束并保留原库。全部处理成功后，工具关闭 SQLite 连接，把临时库重命名为目标文件；没有任何变化时不替换文件。完整同步还要求必需表非空。

每个键解析时实际读取的 bundle 连同 manifest 中的 MD5 和大小写入 `source_bundle`（数据源、键、bundle 各一行），随该键的数据一起替换。`sync` 按这些记录判断变化：对 manifest 产生的每个键，没有记录、记录的 bundle 不在 manifest 中或 MD5／大小不同、或按命名规则应读取的 bundle 不在记录中，就重新提取；已记录但 manifest 不再产生的键，删除其范围数据。其余键不读取 bundle。没有范围列的表（`battle_manager_*`）只追加或替换，不随键删除。

解析使用至多 `--jobs` 个并行任务，写入线程按键顺序写出；`zjson` 与 `zproto` 列在解析任务中压缩。工具使用服务器 GC。

manifest 按深度优先顺序展开，同一 URL 后出现的行覆盖先前的行。行格式支持 MD5 寻址、独立短 pool key，以及只含短 pool key 的 `*_s` 列表；后者不带 MD5，不覆盖带 MD5 的行，manifest 中最终没有 MD5 的 bundle 会使生成失败。生成失败时保留已有 manifest。

## EX 装备技能与旧库升级

`equipment_skill` 数据源从 manifest 列出的 `all_equipment_skill_*.unity3d` 提取 `ExSkillScriptable`，将技能 ID、bundle、asset 路径和完整序列化数据写入 prefab 数据库的 `equipment_skill` 表。Host 从该表读取两条击退曲线和 `EffectType`；来源 bundle 的 MD5 和大小随其它数据源一起记录在 `source_bundle`，参与同步与数据库比较。

已有 **schema 10** prefab 库执行 `sync` 即升级：工具复制已有库，在临时库中将 schema 升为 11 并补入装备技能，其余数据源按记录判断，未变化的不读取 bundle。schema 9 及更早的库用 `sync --rebuild` 重建。

Host 只接受 schema 11，不再读取独立的 `equipment_skills.json`；旧文件可在升级完成后删除。

## 数据契约与验证

提取器直接链接 Host 的 [unit_prefab.proto](../../src/OpenPCR.Host/Schema/unit_prefab.proto) 与 [spine_animation.proto](../../src/OpenPCR.Host/Schema/spine_animation.proto)。[Tables.json](../../tools/OpenPCR.PrefabExtractor/Tables.json) 定义 SQL 表的列名、主键、范围、索引与浮点位宽。`prefab_meta` 必须包含 `schema_version=11`、`unity_version=6000.0.58f2`，完整同步另写入 `resource_version`；schema 10 按上文增量升级，其它不支持的版本须用配套 manifest 和 bundle 重建，不能只改版本标记。

| 列 | 存储格式 |
| --- | --- |
| `prefab_tree.data` | `UnitPrefab` protobuf，`format_version=1`；`SlowEffect.to` 带存在标记，保留显式零值 |
| `cysp_pose.timelines`、`mode_spine_pose.timelines` | `zproto`：`SpineAnimation` protobuf 的 zlib 流，`format_version=1` |
| `spine_pose_setup.data`、`mode_spine_setup.data`、`skill_spine_timeline.properties` | `zjson`：UTF-8 JSON 的 zlib 流 |
| 其它 JSON 列 | UTF-8 文本 |

Host 按列类型检查 BLOB／文本，拒绝未标记或不支持的产品版本。`SpineAnimation` 按资源顺序保留全部时间轴帧、数值和曲线，不缩放数值；附件名与事件字符串的 null 由存在标记区分。浮点字段采用 packed repeated 存储，由标准 writer 保留负零。

`UnitPrefab` 使用 `CodedOutputStream` 按 schema 顺序写出，以位模式判断浮点默认值，保留标准 C# writer 会省略的 `-0f`；读取使用标准 parser。新增单位树字段时修改共享 schema 与 `UnitPrefabBuilder`，再按原 bundle 版本用 `extract --source unit_prefab` 更新，可用 `compare` 核对差异。

Unity Single 提升为 double；SQLite 浮点存为小端 f32／f64 BLOB，JSON double 使用 G17 和显式 `-0.0`。PPtr 保留有符号 64 位身份。提取器只输出原始数据，世界变换、AABB、动画混合和秒到帧换算由消费者执行。bundle 的序列化版本 `0.0.0` 按 `6000.0.58f2` 解释，其它明确版本必须等于该版本。

```bash
OpenPcrAuditMode=Public dotnet run -c Release --project tests/OpenPCR.PrefabExtractor.Tests
extractor compare /data/reference/unit_prefab_native.sqlite3 \
  /data/openpcr-resources/prefab/unit_prefab_native.sqlite3
```

测试覆盖命令行校验、manifest 格式与遍历顺序、整数身份、浮点位模式、CYSP 边界、空范围替换、重复主键、离线缺包、损坏缓存，schema 10 增量升级、EX 装备技能及其来源记录的删除，以及解析失败时保留原输出的行为。比较命令只读扫描全部已定义表，要求行数、主键和全部列一致：
protobuf/BLOB 逐字节比较，`zproto` 列解压后逐字节比较，`zjson` 列先解压再按 JSON 比较，JSON 忽略空白与对象键顺序，保留数组顺序及负零差异。
JSON 数学整数按精确数值比较，包括小数点或指数写法；双方均为非整数时，按有限 double 比较，以兼容不同语言对同一 double 的十进制表示（如 `0.1` 和 `0.10000000000000001`）。
JSON 对象键不得重复；非整数超出非零有限 double 范围时拒绝比较。退出码 0 表示一致。
数据库文件的页布局、JSON 文本排版及 zlib 字节流不要求一致。

工具按输入键顺序写出，完整建库使用 prefab ID 升序；比较命令仍会报告归属列的任何差异。
CYSP 段解析失败会使本轮提取失败，保留原输出数据库。

AssetsTools.NET 的 bundle/type-tree 读取方式见其[官方文档](https://github.com/nesrak1/AssetsTools.NET/wiki/Getting-Started%3A-Bundle-file-reading)。
