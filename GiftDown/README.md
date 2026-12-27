# GiftDown

获取 B 站直播礼物清单并下载图标。

[GiftData.cs](GiftData.cs) 定义礼物数据结构，[UpdateClass.cs](UpdateClass.cs) 检查和更新本地资源，[DownClass.cs](DownClass.cs) 负责下载。将 `DownloadGifts` 设为 `"true"` 后，图片会保存到工作目录下的 `Gifts/`。
