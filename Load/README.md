# Load

启动时初始化日志、会话、数据库和定时任务。

[LoadClass.cs](LoadClass.cs) 中的 `LoadMainBefore` 在配置校验通过后执行，依次初始化日志、会话、MySQL、图像内存池和定时任务。排查启动问题时，可按这里的调用顺序对照日志。
