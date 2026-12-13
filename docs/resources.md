# 资源准备

OpenPCR 不附带游戏资源。运行前需要一个资源根目录，放入 masterdata 和 prefab 两个数据库：

```text
<resources>/
  masterdata/<版本>_unhashed.db       客户端主数据，可以放多个版本
  prefab/unit_prefab_native.sqlite3    从客户端资源包提取的战斗资源
  cache/                               PrefabExtractor 的下载缓存，可以删除
```

程序只读打开这两个数据库，不会修改、下载或替换它们；资源根的位置由调用方传入，不做搜索。

数据库按不可变文件打开，SQLite 不再为每次查询检查文件是否被改动。更新资源（包括用 PrefabExtractor 增量同步）时，要在没有会话打开该文件时进行，或者写到新文件再替换。使用 WAL 日志模式的数据库会被拒绝，需先执行 checkpoint，再设为 `PRAGMA journal_mode=DELETE`。

## 资源版本号

资源版本号是十二位数字，例如 `202611101034`。客户端每次更新资源都会发布一个新版本，资源清单（manifest）、masterdata 和资源包都属于某个版本。请求的 `MasterVersion` 用它选择 masterdata 文件。

本仓库的示例和文档统一使用 `202611101034`。

## masterdata

要求是标准 SQLite 数据库，表名和列名已还原为明文（例如 `unit_data`、`skill_data`）。客户端下载的 masterdata 是加密的，表名也经过哈希；本项目不提供获取、解密或还原工具。

[cc004/autopcr](https://github.com/cc004/autopcr) 的数据库准备流程（见其 [dbmgr.py](https://github.com/cc004/autopcr/blob/main/autopcr/db/dbmgr.py)）产出的同版本数据库格式兼容，复制为 `masterdata/<版本>_unhashed.db` 即可；文件名后缀是 OpenPCR 的部署约定，重命名不能完成格式转换。

数据库要保留完整的表、列和数值，不要手工补行或改值。表名未还原或文件不是 SQLite 时，OpenPCR 打开时就会报错并说明原因。

## prefab 库

用 [PrefabExtractor](tools/prefab-extractor.md) 从客户端资源包生成：

```bash
extractor sync --resources /data/openpcr-resources --version 202611101034 \
  --server https://<资源服务器>
```

工具下载该版本的资源清单和所需的资源包（约 9500 个、1.6 GB，缓存在 `<resources>/cache`），生成约 230 MB 的数据库。资源服务器地址由使用者提供，没有预设值。之后换用新版本时再次执行 `sync`，只下载有变化的资源包。

## 版本配对

masterdata 与 prefab 库应取自同一资源版本，这时推演与该版本的客户端一致。

prefab 库的版本可以比 masterdata 新。资源更新通常只新增单位和效果，已有资源在两个版本之间相同时结果不变；某个资源在两个版本之间被修改过时，按 prefab 库的版本取值。prefab 库比 masterdata 旧时可能缺少场景用到的单位，准备阶段会报错并指出缺少的单位。

一个资源根只有一个 prefab 库，masterdata 可以有多个版本。需要同时保留多个 prefab 版本时，使用多个资源根。

## 检查部署

```bash
extractor status --resources /data/openpcr-resources
editor catalog --resources /data/openpcr-resources --master-version 202611101034 --kind units --limit 5
editor validate --resources /data/openpcr-resources --input examples/battles/trial.json
```

- `status` 显示 prefab 库的 schema、记录的资源版本和各类资源的数量，当前版本的 OpenPCR 能使用时退出码为 0。
- `catalog` 能列出角色，说明 masterdata 可读。
- `validate` 完成整个准备阶段：解析请求、计算养成、检查场景所需的 masterdata 行和单位资源。通过后再用 Runner 运行完整战斗。

`editor` 和 `extractor` 的定义见 [BattleEditor](tools/battle-editor.md) 和 [PrefabExtractor](tools/prefab-extractor.md)。

进程运行期间不要替换资源文件；更新资源前先结束正在使用它的 Runner、Worker 或程序。
