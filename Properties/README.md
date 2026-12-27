# Properties

配置本地调试端口、环境和 Swagger 启动页。

[launchSettings.json](launchSettings.json) 定义 HTTP、HTTPS 和 IIS Express 调试配置。部署时主程序由 [Program.cs](../Program.cs) 读取 `BindAddress` 和 `Host` 来确定监听地址。
