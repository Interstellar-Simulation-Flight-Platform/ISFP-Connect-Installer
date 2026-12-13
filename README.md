# ISFP-Connect Installer

WPF 单文件安装程序，将编译后的 ISFP-Connect 打包为一个自解压安装器。

## 前置条件

1. **.NET 8 SDK** — 编译 WPF 安装程序
3. **Windows 10+** — 目标运行环境

## 构建

```cmd
.\build.bat
```

构建步骤：

1. `dotnet publish -p:UninstallerOnly=true` 编译卸载器（单文件、自包含，仅卸载流程，不含软件压缩包）
2. `dotnet publish` 编译 WPF 安装程序（单文件、自包含），卸载器以资源形式内嵌
3. ZIP 压缩 `build/release/ISFP-Connect/` 全部文件
4. 将 ZIP 数据嵌入到 exe 尾部（通过标记 `ISFP_ZIP_START` / `ISFP_ZIP_END` 定位）

输出：`build/ISFP-Connect-Installer.exe`（约 450 MB，包含完整应用）

## 安装流程


| 页面     | 说明                                |
| -------- | ----------------------------------- |
| 欢迎     | 显示应用名称和版本                  |
| 模式选择 | 安装 / 修改 / 卸载                  |
| 更新日志 | 显示版本变更内容                    |
| 许可协议 | 用户确认许可                        |
| 选项     | 桌面快捷方式、开始菜单快捷方式      |
| 安装路径 | 默认`C:\Program Files\ISFP-Connect` |
| 准备安装 | 确认配置                            |
| 安装中   | 解压文件、创建快捷方式              |
| 完成     | 自动运行（勾选时）                  |

## 安装目录结构

```
C:\Program Files\ISFP-Connect\
├── ISFP-Connect.exe
├── _internal\         # Python 运行时 + Qt6 依赖
├── src\               # 应用代码
├── data\              # 用户数据
├── logs\              # 日志
├── update\            # 更新缓存
└── uninst\
    └── ISFP-Uninstaller.exe   # 卸载器
```

## 技术细节

- 使用 `mt.exe` 嵌入 `app.manifest`（requireAdministrator），安装时需要管理员权限
- 安装程序采用 WPF 无边框窗口 + 自定义标题栏
- ZIP 数据通过字节标记定位，运行时由 `InstallPage` 提取
- 卸载器由同一项目以 `UninstallerOnly=true` 编译，仅保留卸载流程；安装时从安装器内嵌资源释放到 `uninst/` 子目录，注册表 `UninstallString` 指向该文件
- 卸载时保留 `data/` 目录（用户可选）
