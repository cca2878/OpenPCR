# 工具

| 目录 | 用途 |
| --- | --- |
| [OpenPCR.Runner](../docs/tools/runner.md) | 运行、检查和转换战斗请求，从服务器响应导入请求的组成部分，以及 JSON Lines 会话（[Worker 协议](../docs/worker-protocol.md)） |
| [OpenPCR.PrefabExtractor](../docs/tools/prefab-extractor.md) | prefab 数据库的同步、状态检查与比较 |
| OpenPCR.Transcription | UUID 登记和优化区域结构的构建检查 |
| packaging | 打包 `OpenPCR.Host`，见 [开发指南](../docs/development.md#打包) |
| tests | Runner 命令行、版本声明与打包规则的测试 |

构建和测试命令见 [开发指南](../docs/development.md)。工具不附带游戏数据，资源及网络地址由调用者显式提供。
