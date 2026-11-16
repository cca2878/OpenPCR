# 工具

| 目录 | 用途 |
| --- | --- |
| OpenPCR.Runner | 运行战斗请求（[入门](../docs/getting-started.md)）和 JSON Lines 会话（[Worker 协议](../docs/worker-protocol.md)） |
| [OpenPCR.BattleEditor](../docs/tools/battle-editor.md) | 独立场景 JSON 的创建、查询、编辑与准备校验 |
| [OpenPCR.PrefabExtractor](../docs/tools/prefab-extractor.md) | prefab 数据库的同步、状态检查与比较 |
| OpenPCR.Transcription | UUID 登记和优化区域结构的构建检查 |
| tests | BattleEditor 无资源测试和显式指定资源集的集成测试，Runner 命令行测试 |

构建和测试命令见 [开发指南](../docs/development.md)。工具不附带游戏数据，资源及网络地址由调用者显式提供。
