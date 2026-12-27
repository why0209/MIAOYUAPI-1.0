# Redis

缓存直播统计结果并管理过期时间。

[RedisHelper.cs](RedisHelper.cs) 封装 Redis 连接、键值读写和存在性检查。`Set` 的过期时间参数按天计算。未配置 Redis 时，主程序仍可启动。
