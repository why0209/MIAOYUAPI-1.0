using Microsoft.OpenApi.Models;
using System.Reflection;

namespace WebApplicationAPI
{
    /// <summary>
    /// 入口
    /// </summary>
    public class Program
    {
        /// <summary>
        /// 主函数
        /// </summary>
        /// <param name="args"></param>
        public static void Main(string[] args)
        {
            if (!Deployment.TryLoad())
            {
                Environment.ExitCode = 2;
                return;
            }
            if (args.Contains("--check-config"))
            {
                Console.WriteLine("配置格式检查通过，未连接外部服务。");
                return;
            }
            LoadClass.LoadMainBefore();
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddControllers();
            builder.WebHost.UseUrls($"http://{Deployment.BindAddress}:{Config.Host}");
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(
                c =>
                {
                    c.SwaggerDoc("v1", new OpenApiInfo 
                    { 
                        Title = "MIAOYU API", 
                        Version = "v1", 
                        Description = "直播数据统计与多平台查询接口",
                    });
                    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                    c.IncludeXmlComments(xmlPath, false);
                }
                );
            var app = builder.Build();
            app.MapGet("/", () => Results.Redirect("/swagger/index.html")).ExcludeFromDescription();
            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseAuthorization();
            app.MapControllers();
            app.Run();
        }
    }
}
