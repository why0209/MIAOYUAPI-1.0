# Config

读取部署配置、环境变量和平台会话。

[Deployment.cs](Deployment.cs) 校验数据库连接串、端口和可选参数。[CreatJson.cs](CreatJson.cs) 读取本地会话并定位浏览器。[Config.cs](Config.cs) 保存运行时配置。部署时从[空白模板](../Config.example.json)创建本地配置。
