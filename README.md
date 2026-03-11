# Exchange OWA MFA 方案（适配 Exchange 2016 / 2019 / SE）

本仓库提供一套可落地的 OWA MFA 实施方案，核心是 **IIS 前置 MFA 网关**：
- 不侵入 Exchange 代码；
- 支持 **短信验证码（OTP）** 与 **Authenticator APP（TOTP）**；
- 支持逐步演进为企业级高可用方案。

## 目录
- `docs/architecture.md`：总体架构与生产最佳实践。
- `src/OwaMfaGateway`：MFA 网关参考实现（ASP.NET Core + YARP）。
- `deployment/Install-OwaMfaGateway.ps1`：IIS 部署脚本。

## 功能点
- MFA 登录流程：用户名 -> 挑战 -> 二次验证 -> 进入 `/owa/`。
- 第二因子：
  - SMS OTP（可对接任意短信服务商）；
  - TOTP（兼容 Google/Microsoft Authenticator）。
- 反向代理守护：未完成 MFA 时禁止进入 OWA。

## 推荐实施步骤
1. 在 DMZ/边界层部署 Gateway（Windows + IIS + ASP.NET Core Hosting Bundle）。
2. 内网 Exchange OWA 只允许 Gateway 访问，阻断外网直连。
3. 优先为管理员组启用 TOTP 强制策略；普通用户可短信兜底。
4. 接入企业短信平台、AD 用户目录、集中日志与告警平台。

## 快速部署（示例）
```powershell
# 1) 发布后将网关文件拷贝到 D:\apps\OwaMfaGateway
# 2) 执行部署
.\deployment\Install-OwaMfaGateway.ps1 -SiteName "Default Web Site" -GatewayPath "D:\apps\OwaMfaGateway" -OwaBackendUrl "https://exchange01.contoso.local/"
```

## 说明
- 当前代码为参考基线，已包含短信与 TOTP 双通道。
- 生产环境请将内存存储替换为 Redis/SQL，并补充设备风控与账号锁定策略。
