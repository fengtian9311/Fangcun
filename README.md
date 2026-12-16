# 方寸 Fangcun

Windows x64 工作任务看板，按周管理四象限任务。

- 拖拽任务调整顺序或切换象限，直接勾选子任务。
- 按截止日期切换周视图，未排期任务在每周的对应象限中显示，也可单独筛选。设置截止时间后，任务只在对应周显示。周总结不计入未排期任务。
- 实时倒计时，右侧汇总完成率和任务清单，可填写本周感悟并复制周总结。

## 成果链接

打开任务详情，可粘贴 HTTP/HTTPS 网址或本机绝对路径，也可选择多个文件或逐个添加文件夹。保存后，点击任务卡片上的成果数量即可查看、打开和复制地址。关联路径可被搜索，复制周总结时不会附带路径。

只保存地址，不复制原文件。文件移动后需重新关联。常用文档、图片等使用默认程序打开，其他文件在资源管理器中定位。移除关联不会删除文件。

## 使用

在装有 .NET Framework 4.8 和 Microsoft Edge WebView2 Runtime 的 Windows 10/11 x64 系统上运行 Fangcun.exe。首次启动为空白看板。

任务和周感悟保存在 %LOCALAPPDATA%\Fangcun\Data。修改时保留上一版 .bak 文件。周统计按任务截止日期和当前完成状态计算。

## 从源码构建

本项目使用 C#、Windows Forms 和 WebView2。构建脚本使用 Visual Studio 2022 Build Tools 自带的 WebView2 程序集。请检查 build.ps1 中的 $ide、$core 和 $loader 路径，确保指向同版本的 Microsoft.Web.WebView2.Core.dll 和 x64 WebView2Loader.dll。

在 Windows PowerShell 中进入项目目录，运行 .\build.ps1。生成的 Fangcun.exe 包含界面和加载器，首次运行会将加载器写入本地应用数据目录。

运行 .\Fangcun.exe --check 可执行冒烟测试。测试数据写在当前目录的 CheckData，结果写入 test.log。重复测试会保留测试任务，便于验证重启后的读取。

