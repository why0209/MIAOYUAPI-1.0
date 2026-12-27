# MySQLData

初始化 MySQL 库表、索引和直播数据模型。

[MySQLClass.cs](MySQLClass.cs) 组织启动流程，[MySQLTools.cs](MySQLTools.cs) 建立连接、检查库表和索引并导入可选数据。`MySQL` 对应主库，`MySQLLivingData` 对应直播明细库。各实体类定义表字段。
