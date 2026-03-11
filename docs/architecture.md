# Exchange OWA MFA 架构设计（2016/2019/SE）

## 目标
- 为 OWA 增加第二因子认证，兼容短信 OTP 与 Authenticator TOTP。
- 尽量不改 Exchange 原生代码，优先采用 IIS 前置网关（推荐）。

## 拓扑
1. 外网访问 IIS（MFA Gateway）。
2. Gateway 完成第一步身份确认（可对接 AD/LDAP 或 ADFS）。
3. Gateway 执行第二因子：
   - 短信 OTP：调用短信网关发送一次性验证码。
   - TOTP：校验用户绑定密钥（Google/Microsoft Authenticator 均可）。
4. 二次认证成功后，Gateway 通过反向代理转发到 `/owa`。

## 最佳实践
- OWA 后端仅允许来自 Gateway 的访问（防火墙/ACL）。
- MFA 策略按组分层：管理员强制 APP，普通用户允许短信兜底。
- 开启审计日志：登录来源、失败次数、验证码发送追踪号。
- 风控策略：
  - 连续失败锁定 15 分钟。
  - 异地登录触发强制 TOTP。
  - 设备指纹/UA 风险评分。

## 生产强化项
- 用户目录改为 AD + SQL，禁用内存用户。
- OTP 存储改为 Redis，支持多节点。
- Secrets 存储改为 Windows DPAPI 或 Azure Key Vault。
- 日志接入 SIEM（Sentinel/Splunk/ELK）。
