using Flurl.Http;

namespace WebApplicationAPI.GiftDown
{
    internal class DownClass
    {
        public static async Task DownloadImageAsync(string imageUrl, string saveDirectory, string fileName)
        {
            try
            {
                if (!Directory.Exists(saveDirectory))
                    Directory.CreateDirectory(saveDirectory);
                byte[] imageBytes = await imageUrl.GetBytesAsync();
                string savePath = Path.Combine(saveDirectory, fileName);
                await File.WriteAllBytesAsync(savePath, imageBytes);
            }
            catch (Exception ex)
            {
                LogHelper.Info($"下载失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 删除文件和压缩包
        /// </summary>
        /// <param name="folderPath"></param>
        /// <param name="zipPath"></param>
        /// <returns></returns>
        public static async Task DeleteFilesAndFolderAsync(string folderPath, string zipPath)
        {
            try
            {
                if (File.Exists(zipPath))
                {
                    await Task.Run(() => File.Delete(zipPath));
                }
                if (Directory.Exists(folderPath))
                {
                    var files = Directory.GetFiles(folderPath);
                    foreach (var file in files)
                    {
                        await Task.Run(() => File.Delete(file));
                    }
                    // 删除文件夹
                    await Task.Run(() => Directory.Delete(folderPath, true));
                }
            }
            catch (Exception ex)
            {
                LogHelper.Info($"删除操作失败: {ex.Message}");
            }
        }
    }
}
