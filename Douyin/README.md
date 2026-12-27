# Douyin

解析抖音视频链接并整理直播统计。

[DouyinRequestClass.cs](DouyinRequestClass.cs) 访问解析服务，[DouyinVideoClass.cs](DouyinVideoClass.cs) 处理视频结果。当前 [DouyinController.cs](../Controllers/DouyinController.cs) 开放了 `DouyinHybrid`，部分直播接口仍停用。直播消息解码见 [DouyinLivingData](../DouyinLivingData/)。
