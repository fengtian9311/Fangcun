# 方寸 Fangcun

Windows x64 工作任务看板，按周管理四象限任务。

- 拖拽任务调整顺序或切换象限，直接勾选子任务。
- 按截止日期切换周视图，单独查看未排期和往周逾期任务。
- 实时倒计时，右侧汇总完成率和任务清单，可填写本周感悟并复制周总结。

## 使用

在装有 .NET Framework 4.8 和 Microsoft Edge WebView2 Runtime 的 Windows 10/11 x64 系统上运行 Fangcun.exe。首次启动为空白看板。

任务和周感悟保存在 %LOCALAPPDATA%\Fangcun\Data。修改时保留上一版 .bak 文件。周统计按任务截止日期和当前完成状态计算。

## 从源码构建

本项目使用 C#、Windows Forms 和 WebView2。构建脚本使用 Visual Studio 2022 Build Tools 自带的 WebView2 程序集。请检查 build.ps1 中的 $ide、$core 和 $loader 路径，确保指向同版本的 Microsoft.Web.WebView2.Core.dll 和 x64 WebView2Loader.dll。

在 Windows PowerShell 中进入项目目录，运行 .\build.ps1。生成的 Fangcun.exe 包含界面和加载器，首次运行会将加载器写入本地应用数据目录。

运行 .\Fangcun.exe --check 可执行冒烟测试。测试数据写在当前目录的 CheckData，结果写入 test.log。重复测试会保留测试任务，便于验证重启后的读取。
