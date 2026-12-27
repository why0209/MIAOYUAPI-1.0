# .config

管理项目使用的 .NET 本地工具。

[dotnet-tools.json](dotnet-tools.json) 固定了 dotnet-ef 的版本。需要使用这个工具时，在仓库根目录执行 `dotnet tool restore`。主程序启动时的建表逻辑在 [MySQLData](../MySQLData/) 中。
