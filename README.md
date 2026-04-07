# ProcMan

![License](https://img.shields.io/github/license/fjh-seattle/focus-mem)
![Platform](https://img.shields.io/badge/platform-Windows-blue)
![.NET](https://img.shields.io/badge/.NET-net10.0-blue)

ProcMan 是一个轻量级的Windows进程管理工具，允许用户暂停、恢复进程以及清理进程内存占用。它提供了一个简单的命令行界面，方便用户管理系统中的进程。

## 功能特性

- 列出进程：显示系统中所有正在运行的进程名称，并标注已被暂停的进程
- 暂停进程：暂停指定名称的所有进程实例的执行
- 恢复进程：恢复指定名称的所有进程实例的执行
- 内存清理：在暂停进程时自动清理其内存占用

## 安装方法

### 下载预编译版本

1. 访问 [Releases 页面](https://github.com/cxfjh/proc-man/releases) 下载最新版本
2. 解压下载的文件
3. 运行 `pm.exe`

### 从源代码构建 (运行需管理员权限)

```bash
# 克隆仓库
git clone https://github.com/cxfjh/proc-man.git
cd proc-man
dotnet restore

# 构建项目
dotnet publish
```

## 贡献

欢迎提交 Issue 和 Pull Request 来改进此项目！

## 许可证

本项目采用 MIT 许可证 - 请参阅 [LICENSE](./LICENSE) 文件了解详细信息。

## 支持

如果您遇到问题或有任何建议，请：

- 查看 [Issues](https://github.com/cxfjh/proc-man/issues) 页面
- 提交新的 Issue
- 发送邮件至 2449579731@qq.com

## 致谢

感谢所有为此项目做出贡献的人们。