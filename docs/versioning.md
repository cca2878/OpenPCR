# 版本

OpenPCR 的版本号为 `MAJOR.MINOR.PATCH`。MAJOR 表示复现的游戏客户端版本（游戏目标），MINOR 和 PATCH 记录 OpenPCR 自身的变化。

## 游戏目标

| MAJOR | 游戏目标 |
| --- | --- |
| 1 | cn/11.7.2 |
| 2 | cn/12.6.1 |

- 一个 MAJOR 对应一个游戏目标，一个游戏目标只用一个 MAJOR。已有行不改、不删，只追加。
- MAJOR 从 1 开始，游戏版本随 MAJOR 递增。
- 开始移植新的游戏版本时先追加一行。移植期间使用 `N.0.0` 的开发包，完成后发布 `N.0.0`。

## 版本号的含义

| 段 | 增加的条件 |
| --- | --- |
| MAJOR | 更换游戏目标 |
| MINOR | 推演结果可能变化，或公开 API 有新增、不兼容的改动 |
| PATCH | 结果与 API 都不变：性能、工具、文档、不影响结果的修复 |

公开 API 包括 `OpenPCR.Host` 的 C# 接口、请求与结果 JSON、Worker 协议和 Runner 命令行。Engine、Runtime 等程序集的内部成员不在其中。

MAJOR 只因更换游戏目标而增加，OpenPCR 自身的 API 不兼容改动记在 MINOR，这一点与 SemVer 不同。更换游戏目标时 MINOR、PATCH 归零。

## 构建版本

当前目标为国服 12.6.1，详见 [2.0.0 版本说明](upgrade-2.md)。

NuGet 包 `OpenPCR.Host` 与直接从源码构建的程序用版本后缀区分，程序集的 InformationalVersion 带有同样的后缀。

| 来源 | 版本格式 | 示例 |
| --- | --- | --- |
| 正式包 | `MAJOR.MINOR.PATCH` | `2.1.0` |
| 开发包 | `MAJOR.MINOR.PATCH-dev.g<完整提交号>` | `2.1.0-dev.g0123456789abcdef0123456789abcdef01234567` |
| 源码构建 | `MAJOR.MINOR.PATCH-local` | `2.1.0-local` |

下游引用正式包或开发包的精确版本。同一提交总是得到相同的开发版本，保留对应的 Git 历史即可重建。`-local` 不对应固定的源码，不要用它标识需要保存的结果。打包命令见[开发指南](development.md#打包)。

程序集的 AssemblyVersion 和 FileVersion 只含数字部分，例如上述三种都是 `2.1.0.0`。升级时应整套更新程序集。

## 查看版本

| 入口 | 输出 |
| --- | --- |
| `runner --version` | `OpenPCR 2.1.0 (cn/12.6.1)` |
| Worker 的 `version` 命令 | `{version, gameTarget}`，见 [Worker 协议](worker-protocol.md#运行操作与检查点) |
| C# 的 `EngineBuild.Current` | `Version` 与 `GameTarget`；`ToString()` 与 `runner --version` 相同 |
| v3 [战斗结果](results.md#v3) | `Engine` 字段，结构与 `EngineBuild` 相同 |

## 声明位置

版本和游戏目标只在根目录 `Directory.Build.props` 中声明：

```xml
<VersionPrefix>2.1.0</VersionPrefix>
<OpenPcrGameTarget>cn/12.6.1</OpenPcrGameTarget>
```

`VersionPrefix` 是下一个正式包的版本。正式包分发后，首次改动打包输入时调高版本。发布时在对应提交上打标签 `v<版本>`。README 中的“当前行为参考”与 `OpenPcrGameTarget` 一致。`tools/tests/test_versioning.py` 核对上表、`Directory.Build.props` 与 README 三者一致。
