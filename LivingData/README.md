# LivingData

监听 B 站直播并统计弹幕、礼物和营收。

[LivingDataMain.cs](LivingDataMain.cs) 管理直播监听列表，[LivingMSGClient.cs](LivingMSGClient.cs) 接收消息。[LivingV2](LivingV2/) 解析事件，[LivingDataJsonClass.cs](LivingDataJsonClass.cs) 和 [LivingDataPicClass.cs](LivingDataPicClass.cs) 生成统计结果。[LivingAI](LivingAI/) 提供场次分析。
