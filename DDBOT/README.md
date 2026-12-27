# DDBOT

绘制机器人订阅列表和自定义图片。

[BOTJsonClass.cs](BOTJsonClass.cs) 按平台整理订阅，[BOTPicClass.cs](BOTPicClass.cs) 绘制列表。[BOTAutoPicClass.cs](BOTAutoPicClass.cs) 按 JSON 中的画布大小和图层参数绘图。两个入口分别是 `POST /api/DDBOT/List` 和 `POST /api/DDBOT/Auto`。
