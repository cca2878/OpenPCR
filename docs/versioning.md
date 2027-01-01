# 版本

OpenPCR 的版本号为 `MAJOR.MINOR.PATCH`。MAJOR 表示复现的游戏客户端版本（游戏目标），MINOR 和 PATCH 记录 OpenPCR 自身的变化。

## 游戏目标

| MAJOR | 游戏目标 |
| --- | --- |
| 1 | cn/11.7.2 |

- 一个 MAJOR 对应一个游戏目标，一个游戏目标只用一个 MAJOR。已有行不改、不删，只追加。
- MAJOR 从 1 开始，游戏版本随 MAJOR 递增。
- 开始移植新的游戏版本时先追加一行。移植期间的联调包版本为 `N.0.0-wip.<时间戳>`，完成后发布 `N.0.0`。

## 版本号的含义

| 段 | 增加的条件 |
| --- | --- |
| MAJOR | 更换游戏目标 |
| MINOR | 推演结果可能变化，或公开 API 不兼容 |
| PATCH | 结果与 API 都不变：性能、工具、文档、不影响结果的修复 |

MAJOR 只因更换游戏目标而增加，OpenPCR 自身的 API 不兼容改动记在 MINOR，这一点与 SemVer 不同。更换游戏目标时 MINOR、PATCH 归零。

## 构建版本

打包项目生成 `OpenPCR.Host`。SDK 用 `VersionPrefix` 和可选的 `VersionSuffix` 生成版本，包内程序集的 InformationalVersion 与包版本一致。

包内各程序集的 AssemblyVersion 和 FileVersion 由 SDK 从数字版本生成。例如 `1.2.3` 和 `1.2.3-wip.20261214152345123` 对应的两项版本都是 `1.2.3.0`。升级时应整套更新程序集。

| 用途 | 版本格式 | 示例 |
| --- | --- | --- |
| 正式包 | `MAJOR.MINOR.PATCH` | `1.0.0` |
| 提交开发包 | `MAJOR.MINOR.PATCH-dev.g<完整提交号>` | `1.0.0-dev.g0123456789abcdef0123456789abcdef01234567` |
| 本地联调包 | `MAJOR.MINOR.PATCH-wip.yyyyMMddHHmmssfff` | `1.0.1-wip.20261214152345123` |

下游可精确引用正式包或开发包。开发包将 Git 的 40 位小写提交号写入预发布后缀，重新选择同一提交会得到相同版本。保留对应 Git 历史即可按提交重建。WIP 包的后缀取自打包时的 UTC 时间，精确到毫秒。只在需要新快照时主动打包。打包命令见[开发指南](development.md#打包)。

## 查看版本

| 入口 | 输出 |
| --- | --- |
| `runner --version` | `OpenPCR 1.0.0 (cn/11.7.2)` |
| Worker 的 `version` 命令 | `{version, gameTarget}`，见 [Worker 协议](worker-protocol.md#运行操作与检查点) |
| C# 的 `EngineBuild.Current` | `Version` 与 `GameTarget`；`ToString()` 与 `runner --version` 相同 |
| v3 [战斗结果](results.md#v3) | `Engine` 字段，结构与 `EngineBuild` 相同 |

## 声明位置

版本和游戏目标只在根目录 `Directory.Build.props` 中声明：

```xml
<VersionPrefix>1.0.0</VersionPrefix>
<OpenPcrGameTarget>cn/11.7.2</OpenPcrGameTarget>
```

`VersionPrefix` 是下一个正式包的版本。正式包分发后，首次改动打包输入时调高版本。README 中的“当前行为参考”与 `OpenPcrGameTarget` 一致。`tools/tests/test_versioning.py` 核对上表、`Directory.Build.props` 与 README 三者一致。
