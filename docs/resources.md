# 资源准备

推演前需要在同一资源根目录部署两份数据库。可以直接使用已有文件，也可以用 PrefabExtractor 生成。

```text
<resources>/
  masterdata_<版本>.db    客户端主数据（已还原推演所需表名和列名）
  prefab_<版本>.db        同版本战斗资源，由 PrefabExtractor 生成
  cache/                  PrefabExtractor 的下载缓存，可以删除
```

推演引擎只读打开这两个数据库，不会修改、下载或替换它们；资源根的位置由调用方传入，不做搜索。给定十二位数字版本号后，程序自动按 `masterdata_<版本>.db` 和 `prefab_<版本>.db` 查找并校验 `prefab_meta.resource_version` 与版本号一致。

数据库按不可变文件打开，SQLite 不再为每次查询检查文件是否被改动。更新资源（包括用 PrefabExtractor 增量同步）时，要在没有会话打开该文件时进行，或者写到新文件再替换。使用 WAL 日志模式的数据库会被拒绝，需先执行 checkpoint，再设为 `PRAGMA journal_mode=DELETE`。

## 资源版本号

资源版本号是十二位数字，例如 `202612311512`。客户端每次更新资源都会发布一个新版本，资源清单（manifest）、masterdata 和资源包都属于某个版本。请求的 `MasterVersion` 用它定位同版本的 `masterdata_<版本>.db` 与 `prefab_<版本>.db`。

国服 12.6.1 的提取器要求新版表结构。仓库中的战斗示例使用 `202612311512` 的配套资源。旧的 schema 12 库也可能缺少 UB 演出与特效预热标记。先用本版提取器运行 `status`，若提示特效组件过期，用同版本的 `sync` 补齐。

## 从资源包生成

将示例地址换成实际的 HTTPS 资源服务器根地址。工具使用同一份 manifest，缓存齐全时可省略 `--server` 离线运行。

```bash
extractor sync --with-masterdata --resources /data/openpcr-resources --version 202612311512 \
  --server https://resources.example.invalid
```

## masterdata

国服资源包 `a/masterdata_master.unity3d` 的 TextAsset 包含 SQLite 数据库。表名和列名经过哈希混淆。提取器用内置的 [Rainbow 映射](tools/prefab-extractor.md#rainbow-映射) 还原名称，保留未识别的字段及其数据。只准备主数据库时运行：

```bash
extractor masterdata --resources /data/openpcr-resources --version 202612311512 \
  --server https://resources.example.invalid
```

也可以放入同版本的可读 SQLite，例如 [cc004/autopcr 的数据库准备流程](https://github.com/cc004/autopcr/blob/main/autopcr/db/dbmgr.py) 生成的文件。使用 `masterdata_<版本>.db` 文件名，保留完整的表、列和数值。仅改文件名无法还原标识符。已有库通过校验后默认保留，确需替换时使用 `masterdata --rebuild`。

## prefab 库

已准备好 masterdata 时，可单独运行 `extractor sync` 生成或增量更新 prefab 库，详见 [PrefabExtractor](tools/prefab-extractor.md)。示例版本的 prefab 库约 244 MB。

## 版本配对

OpenPCR 要求 `masterdata_<版本>.db` 与 `prefab_<版本>.db` 使用同一资源版本号，打开时会校验文件名与 `prefab_meta.resource_version` 一致。同一资源根目录下可以并存多组不同版本的成对文件。

## 检查部署

```bash
extractor status --with-masterdata --resources /data/openpcr-resources --version 202612311512
runner validate --resources /data/openpcr-resources --request examples/battles/trial.json
```

- `status --with-masterdata` 检查主库完整性和所需表列，核对 prefab 库的 schema、Unity 版本及资源版本。主库文件名中的版本由部署者保证。旧库还需核对[单位数据格式](tools/prefab-extractor.md#旧库)。
- `validate` 解析请求、读取 masterdata、计算养成并准备示例战斗。通过后再用 Runner 运行完整战斗。

`runner` 和 `extractor` 的定义见 [Runner](tools/runner.md) 和 [PrefabExtractor](tools/prefab-extractor.md)。

进程运行期间不要替换资源文件；更新资源前先结束正在使用它的 Runner、Worker 或程序。
