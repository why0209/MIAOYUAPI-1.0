# Controllers

定义 API 路由、请求参数和响应格式。

从接口路径查找同名控制器。例如 `GET /api/Meyu/MeyuPicturesCount` 对应 [MeyuController.cs](MeyuController.cs)，它根据 `json` 参数选择 JSON 或图片。服务入口和 Swagger 在 [Program.cs](../Program.cs)。
