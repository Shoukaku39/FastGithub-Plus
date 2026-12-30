# FastGithub-Plus

## 项目简介

本项目是一个基于 FastGithub 的自用分支版本。在原项目的基础上新增了更多站点的访问支持。

## 运行环境

- 编译项目需要 .NET 10 SDK，核心项目目标框架为 `net10.0`，Windows 托盘界面仍使用 `.NET Framework 4.5`。
- 回源 HTTP/3 使用 .NET 10 原生 `SocketsHttpHandler` 和系统 MsQuic，无需额外安装 QUIC 库；当前系统不支持 QUIC 或连接失败时会自动回退 TCP。
- 配置项 `UseHttp3` 开启后，HTTP/3 请求使用原始域名作为 SNI 并严格校验服务器证书，同时不使用系统代理。

## 目前支持的站点

- AO3
- Pixiv
- Discord
- GitHub
- Hugging Face（不完全支持）

## 项目渊源与代码传递关系

原仓库（[https://github.com/dotnetcore/fastgithub](https://github.com/dotnetcore/fastgithub)）目前已经 404 失效，本项目是基于 [creazyboyone/FastGithub](https://github.com/creazyboyone/FastGithub) 仓库的代码进行修改的。

## 常见问题：DNS 拦截器异常

FastGithub 的核心原理依赖于 **WinDivert** 驱动来进行网络数据包的底层拦截与处理。

**如果您在运行程序时遇到 `DNS拦截器异常` 或类似报错，通常是被安全软件拦截所致。**

部分杀毒软件（例如**火绒安全**等）的“驱动保护”机制会阻止 WinDivert 驱动的正常加载。解决方法如下：

1. 请进入您的杀毒软件设置，**临时关闭“驱动保护”功能**。
2. 建议将本程序的完整运行目录添加到杀毒软件的**信任区/白名单**中。
3. 重新以管理员身份运行本程序即可。

## 合规声明
根据《中华人民共和国宪法》第四十条之规定：“中华人民共和国公民的通信自由和通信秘密受法律的保护。” 本工具的修改与分享，旨在践行并维护广大网民合法的通信自由。
