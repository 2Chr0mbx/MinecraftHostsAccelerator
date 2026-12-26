# Minecraft Hosts Accelerator

一个为 Minecraft Java 版正版验证连接准备的 Windows 小工具：使用 UsbEAm Hosts Editor 3.62 的 Minecraft 规则（9 个域名、90 个候选 IP），自动测试 TCP 443 建连延迟，把最低延迟的 IP 写入 `hosts`。

原生 WinForms 界面 · .NET Framework 4.8 · 单文件 exe · 无需安装

> 本项目与 Mojang / Microsoft 及 UsbEAm Hosts Editor 的作者无关。它只改变指定域名的 hosts 解析，不绕过正版验证。

![测速完成后的主界面](docs/preview.png)

## 功能

- 启动后自动并发测试 90 个候选 IP，超时 1500 ms。
- 左侧列表按延迟从低到高排序，延迟用颜色区分：
  - 绿色：≤ 80 ms
  - 橙色：81–120 ms
  - 红色：> 120 ms
  - 灰色：超时 / 失败
- 右侧五个按钮：应用最低延迟 IP、重新测速、回滚 hosts 更改、打开本机 hosts 文件、退出程序。
- 重新测速完成后，应用按钮会使用最新一次测速的结果；测速期间应用/重新测速按钮暂时禁用。
- 应用前自动备份原 hosts；只写入自己的 `#MC_ACCEL` 标记，不添加 `#UHE_` 标记；写入后刷新 DNS。
- 应用、回滚后都有独立结果弹窗。失败时提示可能被杀软/安全软件拦截，或程序没有以管理员权限运行。

## 下载与运行

从 [Releases](https://github.com/2Chr0mbx/MinecraftHostsAccelerator/releases/latest) 下载：

| 文件 | 说明 |
| --- | --- |
| `MinecraftHostsAccelerator.exe` | 单文件主程序，推荐 |
| `MinecraftHostsAccelerator-v1.0.0.1.zip` | 包含 exe、README、截图、源码的完整包 |

也可以直接使用仓库内的 [`dist/MinecraftHostsAccelerator.exe`](dist/MinecraftHostsAccelerator.exe)。

### 运行环境

- 普通、正常更新的 Windows 10（1903 及以上）或 Windows 11。
- 使用系统自带的 .NET Framework 4.8，**无需另装 .NET 6/8、VC++ 运行库或其它软件**。
- 极老的或经过精简的 Windows 若缺少 .NET Framework 4.8，系统会提示安装。此时安装微软官方 .NET Framework 4.8 即可。
- 程序清单要求管理员权限。双击后会弹 UAC，请点“是”，因为修改 hosts 需要管理员权限。
- 程序未做商业代码签名，Windows SmartScreen 可能显示“未知发布者”；请先核对下方 SHA-256。

## 使用方法

1. 双击 `MinecraftHostsAccelerator.exe`，在 UAC 中点“是”。
2. 等待约 2 秒，左侧会列出 90 个 IP 的延迟，最低的一行标记为“最低延迟”。
3. 需要更新结果时点击“重新测速”；测完后点“应用最低延迟 IP”。
4. 弹出“修改成功。”后，9 个域名已指向本次测速的最优 IP，DNS 缓存已刷新。
5. 要撤销时点击“回滚 hosts 更改”，会删除所有带 `#MC_ACCEL` 标记的行并刷新 DNS。

右侧按钮的完整行为：

| 按钮 | 行为 |
| --- | --- |
| 应用最低延迟 IP | 使用最新一次测速的最低延迟 IP 修改 hosts；测速中按钮不可用 |
| 重新测速 | 重新并发测试全部 90 个候选 IP |
| 回滚 hosts 更改 | 只删除带 `#MC_ACCEL` 的行；没有记录时不改动文件并提示 |
| 打开本机 hosts 文件 | 用记事本打开本机 hosts 文件（继承管理员权限） |
| 退出程序 | 关闭程序；测速线程为后台线程，不会阻止退出 |

如果在“应用”后看到“修改失败。”，常见原因是安全软件拦截了 hosts 写入，或程序没有管理员权限。可以尝试右键程序选择“以管理员身份运行”，或在安全软件中允许后重试。同样的提示也适用于“回滚失败。”。

## 写入规则

应用时只使用这 9 个域名：

```text
resources.download.minecraft.net
libraries.minecraft.net
launcher.mojang.com
launchermeta.mojang.com
sessionserver.mojang.com
api.minecraftservices.com
textures.minecraft.net
redstone-launcher.mojang.com
api.mojang.com
```

每次点击“应用最低延迟 IP”：

1. 读取 hosts，删除 9 个域名原有的映射和所有带 `#MC_ACCEL` 的行（域名比较不区分大小写，忽略行尾注释）。
2. 把原 hosts 备份到：
   `%LOCALAPPDATA%\MinecraftHostsAccelerator\backups\hosts_before_YYYYMMDD_HHMMSS_mmm.txt`
3. 追加 9 行（每行一个域名）：

   ```text
   <最佳 IP> <域名> #MC_ACCEL
   ```

4. 写入后回读校验，再执行 `ipconfig /flushdns`。

也可以直接点击“回滚 hosts 更改”：它**只删除带 `#MC_ACCEL` 的行**。如果应用前这 9 个域名本来有旧映射，它们已经被替换，回滚不会自动恢复；需要时请从备份文件恢复原 hosts。应用写入或校验失败时会尝试从本次备份恢复；回滚失败时也会弹窗给出错误信息，需要时可用应用前的备份手动恢复。

## 实现方法

### 1. 规则数据来源

规则来自 UsbEAm Hosts Editor 3.62 的 Minecraft 规则（规则号 40028，界面上的位置是“In Game - 游戏内相关”），不是随便挑的公共 DNS：

- 9 个域名，见上面的“写入规则”。
- 90 个候选 IP，其中 47 个 IPv4（`13.107.0.0/16`）、43 个 IPv6（`2620:1ec::/32`）。
- 原界面顺序保存在 `src/RuleData.cs` 中；延迟相同时，按这个原始顺序决定先后。
- 旧 Yggdrasil 登录端点 `authserver.mojang.com` 已废弃，当前规则中不再包含它。

候选 IP 是 3.62 时期规则的一个快照，不保证长期可用，也不代表微软官方推荐。

### 2. 并发 TCP 延迟测试

`src/LatencyTester.cs` 对 90 个 IP 同时建立 TCP 443 连接：

1. 为每个 IP 创建 `Socket`，启动各自的 `Stopwatch`，调用 `ConnectAsync(address, 443)`，加入待完成列表。
2. 用 `Task.WaitAny` 等待，直到各自的连接完成，或所有连接共用的 1500 ms 超时到期。
3. 成功连接记录 `Stopwatch.ElapsedMilliseconds`；超时/失败记录为无响应。
4. 最后关闭全部 socket，避免超时连接泄漏。

排序规则：成功的 IP 按延迟升序排在前面；延迟相同按原始候选顺序；超时/失败的排在末尾。这里只测 TCP 443 建连延迟，**不校验证书、不进行 TLS 握手、不测试 HTTP 下载速度**，所以它不等于游戏内延迟。

### 3. WinForms 界面与测速状态

界面由 `src/MainForm.cs` 用纯代码创建，没有窗体设计器文件，也没有第三方 UI 库、图片资源或 NuGet 依赖：

- `ListView`（Details 模式）显示排名、候选 IP、延迟、状态四列。
- 对每个子项设置 `ForeColor`，根据延迟阈值着色；第 1 行用粗体标出“最低延迟”。
- 测速在后台 `Thread` 中执行，结果通过 `BeginInvoke` 回到 UI 线程；测速时“应用”和“重新测速”按钮禁用。
- 每次测速完成时先更新 `_latestBest`，再重新启用“应用”按钮；因此重新测速后一定使用最新结果。全部超时则没有最佳 IP，不会写入。
- 主窗体嵌入 `app.manifest`：`requireAdministrator`、系统 DPI 感知。
- 应用/回滚的结果、错误和备份路径通过 `MessageBox` 显示；按钮文本和颜色全部来自原生 WinForms 控件。

### 4. hosts 的修改、校验与备份

`src/HostsStore.cs` 是唯一修改 hosts 的地方：

- 读取：`StreamReader` 自动检测 UTF-8 BOM，按 `\r\n`、`\n`、`\r` 拆行。
- 判断域名映射：去掉行内 `#` 后面的注释，忽略大小写比较域名；这样旧 UsbEAm 规则或手写的旧映射也会被清理。
- 备份：写入前用 `File.Copy` 保存原文件，备份名带毫秒时间戳，重复时追加序号。
- 写入：追加 9 行后以 UTF-8（无 BOM）+ CRLF 写回；随后回读并校验确实有 9 条 `#MC_ACCEL` 和全部 9 个域名。写入或校验异常时，尝试从备份恢复。
- 刷新 DNS：调用系统 `ipconfig.exe /flushdns`，超时为 10 秒；hosts 写入成功但 flush 失败时会单独给出警告。
- 回滚：只删除带 `#MC_ACCEL` 的行；没有记录时返回“无改动”，不重写文件、不刷新 DNS。

### 5. 出错时的界面提示

应用和回滚都捕获异常：失败弹窗会显示“修改失败。”或“回滚失败。”，并提示可能被安全软件（杀软）拦截，或程序没有以管理员权限运行；若修复/权限调整后仍失败，弹窗会带上具体错误信息。应用成功时显示“修改成功。”、目标 IP 和备份路径；回滚成功时显示移除的条数。

### 6. 项目结构

```text
.
├─ README.md
├─ src/
│  ├─ RuleData.cs         9 个域名、90 个候选 IP 和常量
│  ├─ LatencyTester.cs    并发 TCP 443 测速
│  ├─ HostsStore.cs       hosts 读取、改写、备份、校验、回滚、flushdns
│  ├─ AppOptions.cs       命令行参数（测试用）
│  ├─ MainForm.cs         WinForms 界面与状态管理
│  ├─ Program.cs          入口、异常兜底
│  ├─ app.manifest        管理员权限清单
│  └─ build.ps1           构建脚本
├─ docs/preview.png       界面截图
└─ dist/MinecraftHostsAccelerator.exe  已构建的程序
```

### 7. 自行编译

只需要 Windows 自带的 .NET Framework C# 编译器 `csc.exe`（在 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319`），不需要 Visual Studio、MSBuild 或 NuGet：

```powershell
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

输出为 `build\MinecraftHostsAccelerator.exe`。核心编译选项为：

```text
/target:winexe /optimize+ /platform:anycpu /codepage:65001
/win32manifest:app.manifest
/reference:System.dll /reference:System.Core.dll
/reference:System.Drawing.dll /reference:System.Windows.Forms.dll
```

源代码为 C# 5 语法，兼容 Windows 10/11 自带的 .NET Framework 4.8。
`csc.exe` 的重新编译可能产生与 Release 不同的哈希（非确定性构建），功能相同。

### 8. 测试与验证

开发时在临时 hosts 副本和临时备份目录上验证了：

- 自动测速、重新测速，以及重新测速后应用最新结果；
- 旧域名映射/旧 `#MC_ACCEL` 行替换为 9 条新行，写入前备份，写入后刷新 DNS；
- 回滚后删除 9 条标记行，并能与原始 822 字节 hosts 基线逐字节一致；
- 无标记时回滚不改文件；
- 7 组底层逻辑测试：规则清单与原始 3.62 脚本/UI 数据逐项一致（9 个域名、90 个 IP、47 个 IPv4 + 43 个 IPv6）、映射替换、往返恢复、重复应用、失败保护、空回滚、参数解析。

延迟测试结果会随网络状况变化，以上验证只说明逻辑正确，不保证某个 IP 长期可用。

## 高级参数

主程序支持以下命令行参数（一般使用不需要；方便测试时指定临时 hosts，避免改真实文件）：

```text
--hosts-path <路径>     使用指定的 hosts 文件
--backup-dir <目录>     指定备份目录
--timeout-ms <毫秒>     单次连接超时，100–10000，默认 1500
```

## 已知限制

- 只比较 TCP 443 的建连耗时，不校验证书、不测试下载速度，也不代表游戏内延迟。
- 候选 IP 来自 3.62 时期的规则快照；网络、路由或服务端变化后，同一 IP 的延迟或可用性可能变化。
- 回滚只删除 `#MC_ACCEL` 行，不会恢复应用前的旧域名映射；原文件在备份目录中。
- 程序未签名；SmartScreen 或安全软件可能提示未知发布者或拦截写入。
- 需要管理员权限，且只支持 Windows 10/11（使用系统自带 .NET Framework 4.8）。

## 版本记录

| 版本 | 说明 |
| --- | --- |
| v1.0.0.1 | 删除界面顶部副标题和底部说明文字；其余功能不变 |
| v1.0.0 | 首个图形版：自动测速、彩色延迟列表、应用/回滚、备份与结果弹窗 |

## 校验（v1.0.0.1）

```text
MinecraftHostsAccelerator.exe
SHA-256: 74624326A5FA14BE2B53CCCED3C47DB1937A1D823EE414F03D4479599C33B953

MinecraftHostsAccelerator-v1.0.0.1.zip
SHA-256: 350BB4D7791C6603AB1FFFF40574BE93F943E3BFDDA07E5B53C74A0AC95D5644
```
