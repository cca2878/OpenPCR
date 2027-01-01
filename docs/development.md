# 开发指南

本页面向修改 OpenPCR 源码的贡献者。命令在仓库根目录执行。

## 项目结构

| 项目 | 职责 |
| --- | --- |
| `src/OpenPCR.Engine` | 战斗模型：初始化、行动、数值、状态、生命周期与结算 |
| `src/OpenPCR.Runtime` | 离线运行所需的时钟、随机数、对象身份和几何计算 |
| `src/OpenPCR.Platform` | 外部依赖的最小边界；不支持的调用直接报错 |
| `src/OpenPCR.Support` | 数值约定、异常和准备边界的辅助类型 |
| `src/OpenPCR.Growth` | 从养成数据和 masterdata 计算角色、敌人和队伍参数 |
| `src/OpenPCR.BattleInputs` | 准备阶段生成、交给战斗使用的数据 |
| `src/OpenPCR.Checkpoint` | 对象图的捕获与恢复 |
| `src/OpenPCR.Host` | 请求解析、准备流程、资源装配和战斗会话；对外的 C# 接口 |
| `src/OpenPCR.ServerImport` | 把游戏服务器响应转换为账号、角色、对手等请求输入 |
| `tools/` | Runner、PrefabExtractor、源码检查分析器 OpenPCR.Transcription，以及 NuGet 打包项目 `packaging` |
| `tests/` | 各项目的测试，均为控制台程序 |

一场战斗分两个阶段：准备阶段从请求计算出全部参数，运行阶段只读取准备好的数据推进战斗，不再回到养成计算。

Engine 和 Runtime 保持 C# 9，并保持原有的类型边界、成员签名、随机数消耗顺序、浮点运算顺序和协程顺序；准确度依赖这些顺序，改动前先读 [AGENTS.md](../AGENTS.md)。

## 构建

```bash
dotnet build OpenPCR.slnx -c Release
dotnet build OpenPCR.slnx -c ReleaseOptimized
```

`Release` 是参照版。`ReleaseOptimized` 用同一份源码编译，启用 `OPENPCR_OPTIMIZED` 区域内的性能优化，结果必须与参照版逐字节相同。

构建模式属性 `OpenPcrAuditMode` 默认为 `Public`，也可以显式写 `-p:OpenPcrAuditMode=Public`。不要禁用分析器、压制 PCR001／PCR005，或定义 `OPENPCR_EMIT_AUDIT_METADATA`。

## 测试

先完成 Release 构建。以下测试不需要游戏资源：

```bash
dotnet run --no-build -c Release --project tests/OpenPCR.Transcription.Tests
dotnet run --no-build -c Release --project tests/OpenPCR.Runtime.Tests
dotnet run --no-build -c Release --project tests/OpenPCR.Checkpoint.Tests
dotnet run --no-build -c Release --project tests/OpenPCR.Host.Tests
dotnet run --no-build -c Release --project tests/OpenPCR.Growth.Tests
dotnet run --no-build -c Release --project tests/OpenPCR.PrefabExtractor.Tests
dotnet run --no-build -c Release --project tests/OpenPCR.Bindings.Tests
python tools/tests/test_runner_cli.py -v
python tools/tests/test_versioning.py -v
python tools/tests/test_packaging.py -v
dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll schema --check docs/schemas
```

- 测试项目是控制台程序，用 `dotnet run`，不用 `dotnet test`。
- Host.Tests 用 `-- --list` 列出用例组，`-- --only <组名>[,<组名>...]` 只运行指定的组；一组失败后其余组照常运行，结束时汇总并以退出码 1 返回。
- `CheckpointLayout` 核对检查点静态字段的声明类型、字段名、字段类型和处理策略。类型标识保留程序集简单名、类型全名及泛型实参，排除程序集版本。仅升级版本无需更新布局指纹。静态字段发生变化时，先审查字段和策略，再更新 `CheckpointStatics.ExpectedLayout`。
- Bindings.Tests 检查 Host、Growth 和 BattleInputs 里按名字访问的成员是否存在；输出目录不在仓库内时用 `-- --root <仓库根>` 指定源码位置。
- `schema --check` 确认 [schemas](schemas/) 与代码一致。修改请求或时钟的记录类型后，用 `schema --write docs/schemas` 重新生成。

以下测试需要 `202611101034` 的资源根：

```bash
dotnet tests/OpenPCR.Host.Tests/bin/Release/net10.0/OpenPCR.Host.Tests.dll <resources> --library-api
dotnet run --no-build -c Release --project tests/OpenPCR.Host.Tests -- \
  <resources> --preparation-worker tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll \
  examples/battles/trial.json
python examples/worker_session.py --runner tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll \
  --resources <resources> --request examples/battles/trial.json --max-engine-frames 5000
```

Worker 回归覆盖准备、建场、非法请求和检查点恢复前后的结果一致性；把请求换成 `tests/data/v2/trial.json` 可检查 v2 路径。

### 验证优化版

把上述命令中的 `Release` 换成 `ReleaseOptimized` 分别运行；再对相同的请求和资源运行两版 Runner，逐字节比较 `--csv-dir` 输出的 CSV 和结果 JSON 中每场的 `Settlement`。不要只按耗时或总伤害判断等价。

## 打包

用 [pack.py](../tools/packaging/pack.py) 从 Git 提交打包。脚本导出该提交的源码，在临时目录以 Public 模式构建 Release 和 ReleaseOptimized，标准输出为新包的路径。同名文件已存在时拒绝覆盖。

```bash
pkg=$(python tools/packaging/pack.py --dev HEAD --output ../packages)   # 开发包，HEAD 可换成任意提交
pkg=$(python tools/packaging/pack.py --release --output ../packages)    # 正式包
python tools/tests/test_packaging.py "$pkg"
```

`--release` 要求工作树干净，且 HEAD 带有与 `VersionPrefix` 一致的标签，例如 `v1.1.0`。[版本](versioning.md#构建版本)一节说明各种版本后缀。对外发布的正式包由公开仓库的 CI 在推送标签后用同一命令生成，见 [Releases](https://github.com/cca2878/OpenPCR/releases)。

测试按包的提交或标签核对版本、布局和源码，再用独立的 C# 项目还原、运行，并检查两种配置下 DLL 与 Portable PDB 是否匹配。

需要用包验收未提交的改动时，先 `git add` 新文件，再运行 `pack.py --dev $(git stash create) --output <目录>`。`git stash create` 为当前改动生成临时提交，不改变分支和工作树。临时提交会被 Git 清理，这种包不要作为长期依赖。

| 包内路径 | 内容 |
| --- | --- |
| `lib/net10.0/` | 八个 Release 程序集和同名 PDB |
| `reference/optimized/` | 八个 ReleaseOptimized 程序集和同名 PDB |
| `buildTransitive/OpenPCR.Host.targets` | 默认将符号文件随 OpenPCR 程序集复制到引用项目的输出目录 |
| `reference/src/` | `src/`、分析器、打包项目、构建配置和许可文件 |
| 根目录 | `README.md`、`LICENSE`、`NOTICE.md` 和 NuGet 元数据。正式包的元数据记录仓库地址和提交号 |

需要调用栈中的源码位置时，保留与 DLL 同目录、同一构建的 PDB。显式设置 `CopyDebugSymbolFilesFromPackages` 时沿用引用项目的选择。手动切换到优化版时，须同时替换 DLL 和 PDB。

日常联调不需要打包，下游项目直接引用源码：

```xml
<ProjectReference Include="../OpenPCR/src/OpenPCR.Host/OpenPCR.Host.csproj" />
```

这样构建的版本带 `-local` 后缀，PDB 记录真实源码路径，可直接在 OpenPCR 源码中设置断点。包内 PDB 的路径以 `/_/` 开头，调试时把它映射到对应版本的源码目录。

换机器时可复制验收过的 `.nupkg`，也可从相同提交重新打包。使用 NuGet 内容哈希锁的项目需要原包。离线还原还需要备齐第三方依赖。开发包包含源码快照，按源码的可见范围分发。

## 格式化

```bash
dotnet format OpenPCR.slnx --no-restore
```

只检查不写入时加 `--verify-no-changes`。格式化后检查 diff，不要接受会改变成员命名、访问性、布局、签名或数值运算顺序的建议。

## 源码登记

源码中的 `Migration`、`ImplicitMigration` 和 `Optimization` 属性各保存一个随机 UUID v4，用来标识声明。分析器在两个编译视图中检查 ID 格式、重复 ID、优化区域结构和成员覆盖：PCR001 表示登记或配置错误，PCR005 表示优化结构错误。

- 修改已有登记的正文、重命名或移动它时保留原 ID。
- 同一声明可以带多个 `Migration`，每个有自己的 ID；例如一个方法合并了几处登记时。
- 新增独立登记时生成新的 UUID v4，例如 `python -c "import uuid; print(uuid.uuid4())"`；不要从类型名、内容或旧 ID 推导，也不要复制别的声明的 ID。
- 性能优化只能写在 `OPENPCR_OPTIMIZED` 区域内，并保留完整的参照正文；新增成员必须独立登记，并符合分析器对访问性和成员种类的约束。
- 属性上的登记可以覆盖单个完整访问器正文的替换；指向隐式字段或事件访问器的标记不能代替优化区域登记。

分析器只检查源码结构，行为是否一致要靠测试和运行结果比较。

## 提交规范

提交遵守 [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/)：标题写作 `type(scope): description`，scope 可省略。新功能用 `feat`，缺陷修复用 `fix`，文档、测试、重构、构建、维护用对应类型；破坏兼容性的改动在类型或范围后加 `!`，或在正文末尾写 `BREAKING CHANGE:`。

按功能拆分提交，标题写清具体变化，必要时在正文交代原因、兼容性影响和验证结果：

```text
fix(host): reject ambiguous effect resource IDs
docs: clarify resource deployment inputs
```

提交前运行格式化、检查 diff 并完成相关验证；只暂存自己改动的文件，不用 `git add -A` 或 `git add .`。
