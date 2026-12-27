# ECharts 图表服务依赖

本目录保留 [package.json](package.json) 与 [package-lock.json](package-lock.json)，供维护兼容服务时核对依赖版本。仅安装这些依赖无法启动图表服务。

普通 JSON 查询和主程序启动无需图表服务。需要生成图表时，请自行准备兼容服务并填写主程序的 `ChartUrl`。连接方式和测试命令见[部署指南第 7 节](../README.md#charts)。
