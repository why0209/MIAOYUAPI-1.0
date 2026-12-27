# Timer

定时刷新直播状态并更新主播、粉丝牌和礼物数据。

[TimerManager.cs](TimerManager.cs) 注册 Quartz 任务。[LivingListRefreshJob.cs](LivingListRefreshJob.cs) 负责刷新 B 站直播列表，[UpdateJob.cs](UpdateJob.cs) 按配置更新主播、粉丝牌和礼物资源。抖音定时刷新目前未注册。
