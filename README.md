# MIAOYUAPI 1.0

**[下载 1.0 部署包（Windows x64，ZIP，87.8 MiB）](https://github.com/why0209/MIAOYUAPI-1.0/releases/download/1.0/MIAOYUAPI-1.0-win-x64.zip)** · [版本说明与 SHA-256 校验值](https://github.com/why0209/MIAOYUAPI-1.0/releases/tag/1.0)

解压后按下方“三步启动”配置 MySQL，无需自行编译。

基于 ASP.NET Core 8 的直播数据与多平台查询服务。主程序提供 B 站查询、直播统计、图片输出、菜单及部分第三方接口。如需生成统计图，请另行接入兼容的图表服务。

> [!IMPORTANT]
> **最小部署只需填两条 MySQL 连接串。** `MySQL` 指向主库，`MySQLLivingData` 指向直播明细库。程序自行检查库表，默认只监听 `127.0.0.1:5187`。启动和访问接口无需联网授权，不向授权服务器发送机器信息或请求记录。
>
> 平台查询、图片和图表各有额外依赖。可以先用本地图库计数接口验证数据库，不需要登录任何平台，也不需要 Redis、Node.js、Chrome 或字体。

[快速发布](#quick) · [配置清单](#settings) · [MySQL](#mysql) · [本地运行选项](#local) · [可选服务](#options) · [资源与登录](#assets) · [图表](#charts) · [启动和验收](#verify) · [排错](#errors) · [维护](#maintenance) · [根目录文件](#root-files)

## 已有发布包时，三步启动

1. 安装 Windows x64 的 ASP.NET Core Runtime 8，准备两个 MySQL 库和专用账号，详见[第 3 节](#mysql)。把发布包解压到可写目录，在 `WebApplicationAPI.dll` 所在目录打开 PowerShell。
2. 将 [Config.example.json](Config.example.json) 复制为 `Config.json`，按[最小配置](#minimal)填写账号、密码、服务器和两个库名。已有配置不要覆盖。其他字段保留默认值。
3. 按下面的命令先检查再启动。若只有 GitHub 下载的源码 ZIP，请先按[第 1 节](#quick)编译发布。解压源码后进入含 csproj 的目录，从 `dotnet --list-sdks` 开始执行。

```powershell
dotnet .\WebApplicationAPI.dll --check-config
if ($LASTEXITCODE -ne 0) { throw '请修正配置后再启动' }
dotnet .\WebApplicationAPI.dll
```

看到 `Now listening on: http://127.0.0.1:5187` 后，打开 [本机 Swagger](http://127.0.0.1:5187/swagger/index.html)，或访问 [图库总数 JSON](http://127.0.0.1:5187/api/Meyu/MeyuPicturesCount?json=true)。新库应返回 `code = 0` 和 `count = 0`。如果改了端口，请替换链接中的 `5187`。

## 先准备哪些东西

| 目标 | 需要准备 | 验收结果 |
| --- | --- | --- |
| 仅编译和发布 | Git、能编译 `net8.0` 的 .NET SDK、NuGet 源 | 发布目录里有 DLL、XML 文档和示例配置 |
| 离线检查 | 发布目录、配置文件或环境变量 | `--check-config` 返回 0，不连接 MySQL 或外部服务 |
| 启动主服务 | 两条有效 MySQL 连接串、可用端口、可写工作目录 | Swagger 可打开，图库计数接口能查询主库 |
| 获取平台数据 | 对应平台的合法会话、所需的网关或平台参数、网络访问 | 先测一条只读 JSON 查询 |
| 生成图片和报表 | 字体、静态资源，部分接口还需要图表服务 | 能返回可打开的 PNG |
| 持续运行 | 固定工作目录、日志、备份、进程管理、访问控制 | 重启后仍能读取原有配置和数据 |

本文以 **Windows x64 + PowerShell 7** 为例。项目按 C# 12 编译，包含 Windows x64 的 V8 原生依赖及 Windows 相关调用。其他系统和 ARM64 需要单独验证浏览器、字体、路径和原生库。

<a id="quick"></a>
## 1. 下载并发布

在 GitHub 的 **Code → HTTPS** 复制当前仓库地址。在一个空的工作目录中执行以下命令。

```powershell
$repoUrl = Read-Host '粘贴仓库 HTTPS 地址'
git clone $repoUrl WebApplicationAPI
Set-Location .\WebApplicationAPI
dotnet --list-sdks
dotnet --list-runtimes
dotnet restore .\WebApplicationAPI.csproj
dotnet publish .\WebApplicationAPI.csproj -c Release -p:Platform=x64 -o .\artifacts\api
if ($LASTEXITCODE -ne 0) { throw '发布失败，请先查看编译输出' }
$sourceDir = (Get-Location).Path
$apiDir = (Resolve-Path .\artifacts\api).Path
Set-Location $apiDir
Get-ChildItem
```

编译机需要 SDK。若把发布目录复制到另一台机器，用 `dotnet --list-runtimes` 确认目标机具备 x64 的 `Microsoft.AspNetCore.App 8.0.x` 与 `Microsoft.NETCore.App 8.0.x`。这是依赖运行时的发布方式。请复制整个发布目录，单独复制 DLL 会丢失依赖和资源。

```text
artifacts/api/
├── WebApplicationAPI.dll
├── WebApplicationAPI.deps.json
├── WebApplicationAPI.runtimeconfig.json
├── WebApplicationAPI.xml       Swagger 读取的接口注释
├── appsettings.json           框架日志等配置
├── log4net.config             文件日志配置
├── Config.example.json        空白模板
├── Config.json                自行创建，或全部使用环境变量
├── Pictures/                  随发布复制的图片
├── Resources/                 随发布复制的分词资源
├── Font/                      按需自行放入字体
├── Chrome/                    可选，也可指定浏览器路径
└── Log/、Gifts/               日志及按需下载的礼物资源
```

**后续主程序命令都在发布目录中执行。** 程序通过当前工作目录查找配置、会话、字体和日志。在其他目录执行 `dotnet 路径\WebApplicationAPI.dll` 可能找不到文件。

<a id="settings"></a>
## 2. 填写配置

### 2.1 创建本地文件

对照仓库里的 [Config.example.json](Config.example.json)。已有配置时先备份，保留原文件。

```powershell
if (-not (Test-Path .\Config.json)) {
    Copy-Item .\Config.example.json .\Config.json
}
notepad.exe .\Config.json
```

文件使用 UTF-8，最外层是 JSON 对象。**所有值都用双引号包住**，包括端口和内存大小。可选项留空字符串，字段间用逗号，末尾不要多加逗号。路径中的反斜杠需写成 `\\`。不要把真实配置写入示例文件或提交到 Git。

| 字段 | 是否必填 | 由谁提供、填什么 |
| --- | --- | --- |
| `BindAddress` | 可选 | IPv4 监听地址。默认 `127.0.0.1`，只允许本机直连。先保留默认值 |
| `Host` | 可选 | **端口号**，范围 1–65535，省略或留空使用 `5187`。不要填域名或完整网址 |
| `APIKey` | 按需 | 本地管理密钥。留空时，原本需要管理密钥的操作将拒绝访问。普通只读查询仍可使用 |
| `MySQL` | 必填 | 主库连接串，保存主播、直播列表、事件、粉丝牌和图库等 |
| `MySQLLivingData` | 必填 | 直播明细库连接串，建议使用独立库名 |
| `MaxListenCount` | 可选 | 每个平台的监听数量上限，正整数，默认 `5`。根据机器和数据库负载自行调整 |
| `DownloadGifts` | 可选 | 字符串 `"false"` 或 `"true"`，默认关闭。启用后会在启动和定时更新时按需下载礼物资源 |

<a id="minimal"></a>
### 2.2 可直接修改的最小 Config.json

只需下面两个字段。请将示例的服务器、端口、账号、密码和库名改为自己的实际值。两个库可以使用同一实例上的不同库名。也可以保留完整模板，先只填写这两项。

```json
{
  "MySQL": "Server=127.0.0.1;Port=3306;Database=api_main;User Id=api_user;Password=<主库密码>;Charset=utf8mb4;AllowUserVariables=true;",
  "MySQLLivingData": "Server=127.0.0.1;Port=3306;Database=api_live;User Id=api_user;Password=<明细库密码>;Charset=utf8mb4;AllowUserVariables=true;"
}
```

### 2.3 用环境变量保管密钥

每个模板字段都支持 `WEBAPI_` 加上**全大写字段名**，中间不额外加下划线。优先级为同名环境变量、`Config.json`、代码默认值。环境变量可以完全代替文件。程序没有内置数据库凭据。修改后需要重启进程。

| 配置字段 | 对应变量 |
| --- | --- |
| `APIKey` | `WEBAPI_APIKEY` |
| `MySQL` / `MySQLLivingData` | `WEBAPI_MYSQL` / `WEBAPI_MYSQLLIVINGDATA` |
| `Host` / `BindAddress` | `WEBAPI_HOST` / `WEBAPI_BINDADDRESS` |
| `MaxListenCount` / `DownloadGifts` | `WEBAPI_MAXLISTENCOUNT` / `WEBAPI_DOWNLOADGIFTS` |
| `ChartUrl` / `GatewayUrl` | `WEBAPI_CHARTURL` / `WEBAPI_GATEWAYURL` |

如不希望数据库凭据落盘，可以在发布目录执行以下命令。按提示分别输入完整连接串，格式同上，输入过程不会在终端中回显。

```powershell
$env:WEBAPI_MYSQL = Read-Host '输入主库连接串' -MaskInput
$env:WEBAPI_MYSQLLIVINGDATA = Read-Host '输入明细库连接串' -MaskInput
dotnet .\WebApplicationAPI.dll --check-config
if ($LASTEXITCODE -eq 0) { dotnet .\WebApplicationAPI.dll }
```

需要扫码登录、查看系统状态、更新图库或修改 AI 提示词时，先为服务进程配置本地管理密钥，再启动。以下两种方式任选一种。

```powershell
# 新建测试密钥，不在终端回显
$env:WEBAPI_APIKEY = [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))

# 已有密钥时改用以下命令
# $env:WEBAPI_APIKEY = Read-Host '输入管理密钥' -MaskInput
```

当前终端退出后这些值不会自动保留。长期运行时通过服务管理器或密钥管理工具向实际运行账号注入固定值。直接在终端中生成的临时密钥也不会自动写回文件。项目不自动解析 `.env`。如需检查是否有环境变量覆盖文件，只列名称。

```powershell
Get-ChildItem Env:WEBAPI_* | Select-Object -ExpandProperty Name
```

<a id="mysql"></a>
## 3. 准备 MySQL

1. 先准备空的测试库。已有业务库请先备份。程序会先连接两个目标库。仅在 MySQL 报库不存在时才尝试建库，无需访问 `mysql` 系统库。SqlSugar 会检查主库的表结构和索引。
2. 使用管理员连接 MySQL，可预先执行以下 SQL。示例库名可以修改，修改后同步更新两条连接串。
3. 为应用建立专用账号，限制来源主机，在这两个库范围内授予所需的读写、建表、改表和索引权限。若由应用创建库，还要具备对应建库权限。图库强制更新会清空并重导 `Meyu` 表，单独评估该操作需要的权限。
4. 用应用账号分别连到两个库并执行 `SELECT DATABASE(), CURRENT_USER();`。确认返回的库名、用户和来源符合预期。不要把管理员账号填进应用配置。

```sql
CREATE DATABASE IF NOT EXISTS api_main CHARACTER SET utf8mb4;
CREATE DATABASE IF NOT EXISTS api_live CHARACTER SET utf8mb4;
```

```powershell
Test-NetConnection 127.0.0.1 -Port 3306
mysql --host=127.0.0.1 --port=3306 --user=api_user --password api_main
# 退出 MySQL 客户端后，再测试明细库
mysql --host=127.0.0.1 --port=3306 --user=api_user --password api_live
```

远程数据库请替换服务器和端口并配置可信 TLS。包含分号、引号的密码要按连接串规则引用，再按 JSON 规则转义。程序的批量导入使用 `BulkCopyAsync`。若导入报本地文件加载受限，请与数据库管理员核实服务端策略及客户端 `AllowLoadLocalInfile` 配置，只对可信连接按需启用。连接测试成功后再检查 [初始化逻辑](MySQLData/MySQLTools.cs)。

<a id="local"></a>
## 4. 本地运行选项与旧版迁移

- **旧配置迁移**。先备份原文件，然后以新模板为基础填入两条数据库连接串。按需保留本地管理密钥、端口和其他业务配置。删除旧的授权地址、密钥、初始化向量和证书配置，以及部署环境中对应的变量。应用不再使用这些值。
- **接口与权限**。Swagger 展示已启用的控制器，不再按远端等级过滤。原设备鉴权信息接口已移除。`APIKey` 只保护明确校验它的操作，不能为全部接口提供访问控制。保持本机监听，需要对外提供服务时在受控入口另做认证。
- **监听数量**。首次使用默认上限为每个平台 5 个。已有监听列表超过上限时，请将 `MaxListenCount` 调至不低于已有数量，否则刷新任务会提示超限并跳过。Release 启动时会恢复已有的 B 站监听列表，并可能访问对应平台。不要让多个实例同时写入同一套直播表。
- 对配置中名字以 `Url` 结尾的字段，使用 HTTPS，或同机调试使用 `http://127.0.0.1:端口`。不要在地址中加入用户名、密码、查询参数或片段。标为“基址”的字段末尾不要加 `/`，标为“完整地址”的字段要带接口路径。
- **网络访问**。新建空库且只填写最小配置时，主程序无需访问外部 HTTP 服务。启用礼物下载、设置数据网关、恢复直播监听或调用平台接口时仍需要对应网络。图表默认连接本机 3000 端口，仅在调用图表功能时需要提供兼容服务。

<a id="options"></a>
## 5. 按功能填写可选项

不使用的能力先留空。没有对应的依赖时，相关接口可能返回错误。请逐项配置和测试。项目没有附带通用代理、短链接、解析或音乐网关的服务端。

| 字段 | 作用和填写方式 |
| --- | --- |
| `Redis` | StackExchange.Redis 连接串，如本地测试用 `127.0.0.1:6379,defaultDatabase=0`。空值时缓存读写可能不命中。仅在受控网络内使用，按实际环境配置认证及 TLS |
| `ImgMemory` | ImageSharp 内存池上限，单位 MB。例如 `256`。留空使用库默认值，不能用它限制整个进程内存 |
| `PHPProxy` | 部分请求的 URL 前缀，会直接拼在原地址前。通常留空。它不是系统 HTTP 代理，不能把普通代理端口直接填进去。平台会话仅附加到匹配的平台主机，代理模式下登录态可能不可用 |
| `ChartUrl` | 图表服务基址，留空默认 `http://127.0.0.1:3000`。如使用远端服务，请确认接收方可信，图表请求可能包含直播统计 |
| `TipsUrl` | 图片底部提示语的完整 GET 地址，预期返回纯文本。留空时省略在线提示 |
| `GatewayUrl` | 兼容的数据网关基址。会拼接 `/vtbs.php`、`/medal.php?type=update`、`/medal.php?type=new` 等路径。留空时跳过相关启动导入与定时更新。部分视频处理也依赖此项 |
| `RequestKeyPrefix` | 与自有网关、短链服务约定的请求签名配置。涉及相应 POST 请求时才需要 |
| `MusicUrl` | 音乐服务基址，需要兼容 `/login/qr/key`、`/search`、`/user/detail` 等路由。扫码登录需要服务端支持 |
| `DouyinUrl` / `DouyinBackupUrl` | 主解析服务与备用服务基址。不同功能会追加 `/api/hybrid/video_data` 等路径。按你有权使用的服务填写 |
| `ShortUrl` | 短链接服务的完整 POST 地址。需配合 `RequestKeyPrefix`，部分链路还需 `GatewayUrl` |
| `RedBookUrl` | 图文解析的完整 GET 地址。程序会追加参数 `url`，读取响应中的 `code`、`data` |
| `BiliAccessKey` / `BiliAppKey` | 充电列表等使用 APP 查询的功能需要。只填写获授权使用的凭据 |
| `BiliAppSecret` | 预留的客户端密钥属性，当前查询逻辑未引用时可留空 |
| `BiliImage` / `BiliCover` / `BiliInteraction` | 部分空间查询的可选客户端参数。默认留空。字段为字符串，嵌入 JSON 时要转义引号 |
| `DouyinCursor` / `DouyinInternalExt` | 直播连接模块的可选参数。后者中的 `{roomId}` 会替换为直播间 ID。不要提交含设备标识的值 |
| `Quest` / `Douyin` | 旧版数据库和推送配置，相关初始化目前已注释。一般留空。填值不会自动启用相关功能 |

如需核对路由，查看 [地址组合](Request/BasicUrl.cs)、[HTTP 请求](Request/HttpsRequest.cs) 和 [配置校验](Config/Deployment.cs)。AI 相关接口按各自参数接收服务商凭据。只在受控网络中测试，不要把含密钥的请求链接、Swagger 截图或调试记录发到仓库。

<a id="assets"></a>
## 6. 字体、浏览器、账号与可选数据

### 6.1 图片资源

在主程序工作目录创建 `Font` 文件夹。仓库内的 `Fonts/` 是 C# 源码目录。以下字体因授权和体积原因由部署者自行提供。

```text
Font/
├── Font.ttf
├── MiSans VF.ttf
└── SourceHanSansCN-Medium-2.otf
```

字体文件必须可读取且格式有效。若使用替代字体，请同步修改 [CreatBiliTools.cs](PicturesClass/CreatBiliTools.cs) 和 [BiliFonts.cs](Fonts/BiliFonts.cs) 中的文件名，重新发布，并检查中文、符号、行距和换行。自定义绘图还可能按请求加载其他字体。不要允许外部用户随意指定服务器文件。

- `Pictures/bili/`、`Pictures/menu/` 和 `Resources/` 随主程序发布。个性化用户图片、头像缓存、账号数据及礼物缓存不随仓库发布。
- `DownloadGifts` 默认为 `"false"`，不会自动下载礼物图片。若需要，设置为 `"true"` 并重启。`Gifts/` 为空时将尝试从平台获取礼物图片，需有网络和写入权限。也可以自行准备本地资源。
- `webmssdk.js` 仅供对应直播模块使用，未随仓库提供。若有合法且可信的配套文件，放到主程序工作目录。该文件会作为脚本执行，不要使用来源不明的文件。部分直播控制器和任务在源码中已停用。

### 6.2 账号登录

B 站扫码流程需要 Chrome 或 Chromium。默认在当前工作目录查找 `Chrome\chrome.exe`。也可以为进程配置浏览器的实际路径。该变量是独立设置，不放进 `Config.json`。

```powershell
$env:WEBAPI_CHROME_PATH = Join-Path $env:ProgramFiles 'Google\Chrome\Application\chrome.exe'
Test-Path -LiteralPath $env:WEBAPI_CHROME_PATH
```

如结果为 `False`，请按实际安装位置修改。在配置中设置非空的本地 `APIKey` 并重启后在本机 Swagger 中查找 `GET /api/BiliOther/BiliQRCodeLogin` 或 `GET /api/CloudMusic/CloudQRCodeLogin`，按界面传入自己的 `apikey`，由账号本人扫码并查看本地日志。若二维码长时间不返回，先检查浏览器路径、字体、登录页面和外部服务状态。不要反复并行发起登录。

| 本地文件 | 内容 |
| --- | --- |
| `Bili_Cookies.json` | B 站会话 |
| `Could_Cookies.json`、`Could_Headers.json` | 音乐会话和登录时保存的请求头。名称按源码保留 `Could` 拼写 |
| `Douyin_Cookies.json` | 对应平台会话 |
| `QQ_Zone_Cookies.json`、`QQ_Vip_Cookies.json` | 兼容旧功能的会话文件。部分接口未开放 |

缺少会话文件时启动会给出提示。若合法迁移已有会话，Cookie 文件必须是可反序列化为 PuppeteerSharp `CookieParam[]` 的 JSON 数组。不要把一整行 HTTP Cookie 字符串直接粘贴进去。仅允许服务账号和管理员读取这些文件。更换文件后重启服务。

### 6.3 首次导入数据

两份文件都放在主程序工作目录，缺失时跳过导入。下方只展示空结构，实际使用时再加入自己的合法数据。

- `bestpai.json` 的结构为 `{"RECORDS":[]}`。每条记录包含数字 `uid`、字符串 `roomid`、`pname`、数字 `pid`、字符串 `puname` 和整数 `rz`。首次初始化空的 `Pais` 表时读取，按 `uid` 去重。
- `meyu.json` 的结构为 `[]`。每个对象包含字符串 `name` 和 `pic_url`，按图片地址去重。首次初始化空的 `Meyu` 表或强制更新时读取。**强制更新会先清空旧表再写入新数据**，请先备份并检查文件。
- 配置了 `GatewayUrl` 且 `Vtbs` 表为空时，主程序会尝试从网关拉取列表。接口应返回包含 `mid`、`uname`、`roomid` 的对象数组。空库首次运行前请先确认服务可用。

<a id="charts"></a>
## 7. 接入可选的图表服务

主程序启动和普通 JSON 查询可以跳过本节。源码和部署包均不附带图表服务实现。`ECharts/` 下的两个 npm 清单仅供核对依赖，安装依赖后仍需自行提供兼容服务。

1. 准备能够接收 HTTP POST 请求并返回 PNG 的服务。各功能的请求路径和参数见 [LivingDataRequest.cs](LivingData/LivingDataRequest.cs)。
2. 在 `Config.json` 中把 `ChartUrl` 填为服务基址，或设置环境变量 `WEBAPI_CHARTURL`。留空时使用 `http://127.0.0.1:3000`。主程序会追加具体路径，请勿把 `/state-charts` 写进基址。
3. 在主程序所在机器上用下方示例测试状态图。使用其他地址时，替换示例中的基址。确认返回的文件能作为 PNG 打开，再重启主程序使配置生效。

```powershell
$sample = '{"data":[{"CPU":25,"RAM":40,"DISK":60}]}'
$png = Join-Path $env:TEMP 'webapi-chart-check.png'
Invoke-WebRequest -Method Post -Uri 'http://127.0.0.1:3000/state-charts' -ContentType 'application/json' -Body $sample -OutFile $png
Get-Item $png | Select-Object FullName,Length
```

图表请求可能包含直播统计或系统使用率。跨机部署时，请使用受控的 HTTPS 地址，只发送给可信服务。

<a id="verify"></a>
## 8. 离线检查、启动和验收

### 8.1 先做离线检查

```powershell
Set-Location $apiDir
dotnet .\WebApplicationAPI.dll --check-config
$LASTEXITCODE
```

- 返回 `0` 表示基本格式通过。此模式不启动 Web 服务，不连接数据库，也不验证密码、建库权限、字体或平台会话。
- 返回 `2` 表示缺项或格式错误。根据终端提示检查两条连接串、监听地址和端口、监听数量、礼物下载开关、URL 与内存设置。确认已替换示例中的数据库密码占位符。
- 如使用新的 PowerShell 窗口，请先直接进入发布目录，并重新加载所需环境变量。`$apiDir` 只存在于创建它的会话。

### 8.2 启动主程序

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
dotnet .\WebApplicationAPI.dll
```

正常启动顺序为读取配置、初始化日志、读取本地会话、检查数据库与索引、按需载入数据、启动任务和 HTTP 服务。空库没有 Cookie 文件时会打印提示，可以继续验收。首次启动可能需要等待建表完成。

### 8.3 从另一个终端验证

```powershell
$base = 'http://127.0.0.1:5187'
$swagger = Invoke-RestMethod "$base/swagger/v1/swagger.json"
$swagger.info
$swagger.paths.PSObject.Properties.Name | Sort-Object | Select-Object -First 12
$result = Invoke-RestMethod "$base/api/Meyu/MeyuPicturesCount?json=true"
if ($result.code -ne 0 -or $null -eq $result.data[0].count) { throw '图库计数查询失败' }
$result.data[0].count
Start-Process "$base/swagger/index.html"
```

1. 端口改动后同步修改 `$base`。根路径 `/` 跳转到 Swagger，未注册的 API 路径返回 404。
2. 查看图库计数。新建空库应为 `0`，已有数据的库应与 `SELECT COUNT(*) FROM Meyu;` 一致。此检查不需要平台会话或本地管理密钥。
3. 在 MySQL 主库检查 `SHOW TABLES;` 和 `SHOW INDEX FROM Living_list;`。明细库中的业务表可能在产生数据后才出现。
4. 再逐项验证平台登录、图片、图表和缓存。某项失败时先回到它对应的配置表。停止前台进程可按 `Ctrl+C`。

<a id="errors"></a>
## 9. 常见问题

| 现象 | 优先检查 |
| --- | --- |
| 找不到 .NET 运行时 | `dotnet --list-runtimes` 是否同时列出 8.0 的 ASP.NET Core 与 .NET 运行时，架构是否为 x64 |
| 编译出现 `Reverse()` 相关错误 | 使用仓库内的 csproj，保留 `LangVersion=12.0`。在干净目录重新还原与发布 |
| 发布后提示缺少多项配置 | 用 `Get-Location` 和 `Test-Path .\Config.json` 确认工作目录。检查文件是否实际为 `Config.json.txt`，并确认服务进程继承了环境变量 |
| JSON 无法读取 | 确认文件为 UTF-8、端口带引号、没有注释或尾随逗号。可运行 `Test-Json -Json (Get-Content .\Config.json -Raw)` 检查语法 |
| 管理接口提示密钥错误 | 默认未设置 `APIKey`。需要管理操作时设置非空本地密钥，重启服务，确认调用方使用相同值。不要把密钥写入公开示例 |
| Swagger 能打开，业务请求失败 | 先测试第 8 节的图库计数。若成功，再检查该业务需要的账号、字体、图表或外部网关。若失败，检查数据库权限与日志 |
| 数据库拒绝访问或建表失败 | 分别用应用账号测试两个库，核对来源 IP、库名、权限、字符集和索引创建。批量导入失败再检查连接策略 |
| 启动时提示 Cookie 文件不存在 | 未登录时属于预期提示。只配置需要使用的平台，并确保工作目录可写 |
| 图片报错、文字缺失 | 确认 `Font/` 下文件名、字体格式、图片资源和读权限。图表字体由外部图表服务加载 |
| 图表请求失败 | 先从主程序所在机器测试 `/state-charts`。确认地址没有重复路径，端口指向图表服务。容器内的 `127.0.0.1` 只指向该容器 |
| 端口占用 | 用 `Get-NetTCPConnection -LocalPort 5187` 查看占用者。确认旧实例状态后再操作，不要盲目结束其他进程 |
| 桌面可运行，后台运行失败 | 核对后台账号、工作目录、环境变量、字体和浏览器路径、日志目录权限、代理和防火墙 |

<a id="maintenance"></a>
## 10. 运行和更新

- **访问范围**。主程序默认仅监听回环地址。Swagger 在生产模式同样可用，部分接口通过查询参数接收密钥，系统状态接口仍会返回操作系统、CPU 和磁盘等运行信息。该接口已排除机器名、用户名和用户域名，发送给状态图表的内容仅包含 CPU、内存和磁盘使用率。不要将这些入口直接开放到公网。需要远程访问时，使用带身份认证、TLS 和访问限制的入口，并关闭查询串日志。
- **依赖检查**。本次发布中 NuGet 对 `log4net` 和 `SixLabors.ImageSharp` 给出了 NU1902 / NU1903 警告。当前保留原项目版本。面向外部用户部署前，请评估受影响功能，在测试环境升级依赖并回归图片处理和日志功能。
- **后台运行**。使用进程管理工具时，将程序设为 `dotnet.exe`，参数设为 `WebApplicationAPI.dll`，起始目录设为实际发布目录。为运行账号注入环境变量，只授予必要的读写权限。如需使用图表，请另外管理对应服务。
- **日志与磁盘**。检查 `Log/log-info.log`、`Log/` 下的滚动日志和终端输出。会话、日志、导入数据、用户图片及备份都应留在受控目录。排错前删除日志中的请求参数、账号、密钥、路径和连接串。
- **升级与回退**。先备份两个库、私有配置和必要的账号文件。在另一目录发布新版本，迁移本地资源，执行离线检查。停止旧实例后启动新实例，再按第 8 节验收。保留旧版本目录。若启动时已改动表结构，回退程序前先确认数据库兼容性。
- **提交前复查**。从仓库根目录执行下列命令，确认私有文件被忽略，再查看待提交清单。不要使用强制添加提交私有配置。曾泄露的凭据要在对应服务端轮换。

```powershell
git check-ignore -v Config.json Bili_Cookies.json Could_Headers.json bestpai.json meyu.json .env
git status --short
git diff --cached --name-only
```

<a id="root-files"></a>
## 11. 根目录文件速查

首次部署时，先把 `Config.example.json` 复制为 `Config.json`，只在副本中填写真实连接串。下面的链接指向源码仓库，编译好的发布包只包含运行所需的文件和随附文档。

| 文件 | 用途 | 什么时候需要打开 |
| --- | --- | --- |
| [Config.example.json](Config.example.json) | 提供主库、直播明细库、监听地址和可选平台的配置模板 | 首次部署或对照新版本补充字段 |
| [README.md](README.md) | 介绍部署步骤、配置字段、验收和常见故障 | 安装、升级或排查启动失败 |
| [WebApplicationAPI.sln](WebApplicationAPI.sln) | 把项目、部署指南和模板放在同一个 Visual Studio 解决方案中 | 用 Visual Studio 打开项目或选择构建平台 |
| [WebApplicationAPI.csproj](WebApplicationAPI.csproj) | 指定目标框架、NuGet 依赖和发布时复制的资源 | 修改依赖或添加需要随程序发布的资源 |
| [Program.cs](Program.cs) | 校验配置，初始化服务，注册控制器路由和 Swagger | 调整启动流程或接口文档 |
| [appsettings.json](appsettings.json) | 设置默认日志级别和请求允许使用的主机名 | 排查框架日志或调整主机名限制，监听地址和端口在 `Config.json` 中设置 |
| [appsettings.Development.json](appsettings.Development.json) | 在 Development 环境下覆盖日志级别，默认不随程序发布 | 本地调试时单独调整日志详细程度 |
| [log4net.config](log4net.config) | 设置控制台、普通文件和滚动错误日志的输出规则 | 调整日志路径、文件大小或备份数量 |
| [.gitignore](.gitignore) | 让 Git 忽略本地配置、登录会话、日志和构建产物 | 新增私有文件时检查忽略规则 |
| [.gitattributes](.gitattributes) | 统一源码与文档换行符，防止 Git 转换 PNG 内容 | 跨系统协作时排查整文件换行变化 |

### 代码入口

| 要调整的内容 | 文件 |
| --- | --- |
| 监听地址、路由和 Swagger | [Program.cs](Program.cs) |
| 启动顺序和后台任务 | [LoadClass.cs](Load/LoadClass.cs) · [TimerManager.cs](Timer/TimerManager.cs) |
| 配置字段、校验和会话路径 | [配置模板](Config.example.json) · [Deployment.cs](Config/Deployment.cs) · [CreatJson.cs](Config/CreatJson.cs) |
| 建库和数据导入 | [MySQLClass.cs](MySQLData/MySQLClass.cs) · [MySQLTools.cs](MySQLData/MySQLTools.cs) |
| 请求地址和图表路由 | [BasicUrl.cs](Request/BasicUrl.cs) · [LivingDataRequest.cs](LivingData/LivingDataRequest.cs) |
