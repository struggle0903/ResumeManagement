# 简历管理系统 PRD

| 文档版本 | v1.2 |
|---------|------|
| 创建日期 | 2026-06-22 |
| 状态 | 草案 |

---

## 1. 产品概述

### 1.1 背景与目标

构建一套**简历管理系统**，分为**后台管理端**与**前台展示端**：

- **后台**：管理员登录后，进行用户/权限管理、个人简历维护、分享链接生成，并查看操作审计与前台访问日志。
- **前台**：通过后台为指定人员生成的带 Token 的 URL，在有效期内匿名访问该人员的个人简历。

### 1.2 目标用户

| 角色 | 说明 |
|------|------|
| 超级管理员 | 系统初始化、用户与角色权限配置、全局审计 |
| 运营/HR 管理员 | 维护简历、生成/吊销分享链接、查看访问统计 |
| 简历主体（被展示人） | 可选：仅维护本人简历（若开放该权限） |
| 访客 | 持有有效分享链接的外部查看者，无需登录 |

### 1.3 产品范围（MVP）

**纳入范围：**

- 后台登录与 RBAC
- 单份简历的 CRUD 与发布
- **简历头像上传**（裁剪预览、替换、删除）
- **项目经历（可选模块）**，支持为每个项目上传**介绍图片**（多图）
- **后台导出简历为 PDF** 并下载
- 带有效期的 Token 分享链接
- 操作审计日志、前台访问日志（含 IP）
- 基础简历展示页（响应式，含项目图片展示）

**暂不纳入（可二期）：**

- 多模板/主题切换、PDF 多版式选择
- 多语言、全文检索
- 短信/邮件通知、Webhook
- 简历版本对比与回滚

---

## 2. 需求补充说明

在原始需求基础上，建议补充以下能力，避免后期返工：

### 2.1 功能补充

| 编号 | 补充项 | 说明 | 优先级 |
|------|--------|------|--------|
| S1 | 简历内容模型 | 明确基本信息、教育、工作、项目、技能等结构化字段 | P0 |
| S2 | 草稿 / 发布状态 | 未发布简历不可通过分享链接访问 | P0 |
| S3 | 分享链接管理 | 列表展示、手动吊销、重新生成、设置过期时间与访问次数上限 | P0 |
| S4 | 登录安全 | 密码强度、登录失败锁定、Token 刷新、可选「记住我」 | P0 |
| S5 | 权限粒度 | 菜单级 + 接口级（如：仅本人可改自己的简历） | P0 |
| S6 | 数据权限 | 超级管理员看全部；普通管理员是否只能管分配给自己的简历主体 | P1 |
| S7 | 头像上传 | 简历头像支持本地上传、预览、替换；限制 jpg/png/webp 及大小 | P0 |
| S8 | 项目经历（可选） | 项目模块可完全不填；填写时支持多项目、排序 | P0 |
| S9 | 项目介绍图 | 每个项目可上传多张介绍图；前台/ PDF 中展示 | P0 |
| S10 | 简历 PDF 导出 | 后台一键下载完整简历 PDF（含头像与项目图） | P0 |
| S11 | 访问统计 | 分享链接维度：总访问次数、独立 IP、最近访问时间 | P1 |
| S12 | 系统配置 | 默认 Token 有效期、站点名称、是否记录 User-Agent | P1 |
| S13 | 软删除 | 用户、简历、分享链接、附件采用逻辑删除，便于审计追溯 | P1 |

### 2.2 非功能需求

| 类别 | 要求 |
|------|------|
| 安全 | 密码使用 ASP.NET Core Identity 默认哈希（PBKDF2）；JWT 鉴权；分享 Token 使用随机高熵字符串，存哈希不存明文 |
| 性能 | 前台只读页首屏 &lt; 2s（常规网络）；列表分页 |
| 可用性 | 后台支持 Chrome/Edge 最新两个大版本；前台移动端可读 |
| 部署 | Kestrel 监听 `0.0.0.0:$PORT`；文件存对象存储或数据库，避免依赖本地磁盘 |
| 合规 | 访问日志含 IP，需在隐私说明中告知；支持日志保留策略（如 180 天） |

### 2.3 技术栈（已确定）

| 层级 | 选型 | 说明 |
|------|------|------|
| 后端 | **.NET 10** + **ASP.NET Core Web API** | RESTful API；依赖注入、中间件、统一异常与鉴权 |
| ORM | **EF Core 10** | Code First 迁移；实体与 `DbContext` 管理表结构 |
| 前端（后台 + 前台） | **React** + **Ant Design** | 后台管理端与简历展示页统一技术栈；路由推荐 React Router |
| 构建工具 | Vite | 前端开发与打包 |
| 数据库 | MySQL 8.0+ 或 PostgreSQL | 与 EF Core Provider 对应（Pomelo / Npgsql） |
| 缓存（可选） | Redis | 登录限流、Token 黑名单、热点配置 |
| 文件存储 | 抽象 `IFileStorage` | 开发可用本地目录；生产使用对象存储（S3/OSS/Azure Blob），避免依赖容器本地盘 |
| PDF 生成 | **QuestPDF** 或 **PuppeteerSharp** | QuestPDF：代码排版、稳定；PuppeteerSharp：复用前台 HTML 模板，样式一致性好 |

**后端项目结构建议：**

```
ResumeManagement/
├── src/
│   ├── ResumeManagement.Api/          # Web API 入口、Controllers、中间件
│   ├── ResumeManagement.Application/  # 应用服务、DTO、业务逻辑
│   ├── ResumeManagement.Domain/       # 实体、枚举、领域接口
│   └── ResumeManagement.Infrastructure/ # EF Core DbContext、仓储、种子数据
├── web/                               # React + Ant Design 前端
└── PRD.md
```

**认证方案：** `Microsoft.AspNetCore.Authentication.JwtBearer` + 自定义 RBAC 权限过滤器/策略。

### 2.4 系统初始化与默认超管

应用首次启动（或执行数据库 Seed）时，自动写入超级管理员账号，用于初始化系统与用户/角色配置。

| 项 | 值 |
|----|-----|
| 登录账号（`username`） | `胡国芳` |
| 初始密码 | `andy@930!.` |
| 绑定角色 | `SUPER_ADMIN`（超级管理员，拥有全部权限） |
| 用户状态 | 启用 |

**实现要求：**

1. Seed 仅在对应用户不存在时创建，避免重复插入。
2. 密码入库前必须经过 Identity 哈希，**禁止明文存储**。
3. PRD 中的初始密码仅用于开发与首次部署；**生产环境部署后应立即修改密码**。
4. 初始超管的 `real_name` 可与 `username` 一致，设为「胡国芳」。

---

## 3. 功能需求详述

### 3.1 后台 — 登录认证

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| AUTH-01 | 用户名 + 密码登录 | 成功返回 JWT Access Token（及 Refresh Token）；支持默认超管账号登录 |
| AUTH-02 | 登出 | 服务端使 Token 失效或清除 Session |
| AUTH-03 | 获取当前用户信息 | 含角色、权限码列表 |
| AUTH-04 | 修改本人密码 | 需校验旧密码 |
| AUTH-05 | 登录失败保护 | 连续 N 次失败锁定 M 分钟（可配置） |

### 3.2 后台 — 用户管理

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| USER-01 | 用户列表（分页、搜索） | 按用户名、状态、角色筛选 |
| USER-02 | 新增/编辑用户 | 用户名唯一；可分配多个角色 |
| USER-03 | 启用/禁用用户 | 禁用后无法登录 |
| USER-04 | 重置密码 | 仅管理员可操作 |
| USER-05 | 逻辑删除 | 删除后不可登录，历史日志保留 |

### 3.3 后台 — 权限管理（RBAC）

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| RBAC-01 | 角色 CRUD | 角色编码唯一，如 `SUPER_ADMIN`、`HR_ADMIN` |
| RBAC-02 | 权限 CRUD | 权限类型：菜单 `MENU`、按钮 `BUTTON`、接口 `API` |
| RBAC-03 | 角色绑定权限 | 多对多 |
| RBAC-04 | 用户绑定角色 | 多对多；权限为角色权限并集 |
| RBAC-05 | 接口鉴权 | 无权限返回 403 |
| RBAC-06 | 前端动态菜单 | 根据权限码渲染侧边栏 |

**建议预置角色：**

| 角色编码 | 说明 |
|----------|------|
| SUPER_ADMIN | 全部权限 |
| HR_ADMIN | 用户只读、简历与分享链接全权、日志查看 |
| RESUME_EDITOR | 简历 CRUD、生成分享链接（可限制仅本人数据） |
| AUDITOR | 仅查看操作日志与访问日志 |

**建议预置权限码（节选）：**

```
system:user:list / create / update / delete / reset-password
system:role:list / create / update / delete / assign-permission
system:permission:list
resume:list / create / update / delete / publish / export-pdf
resume:project:create / update / delete
file:upload / delete
share:link:list / create / revoke
audit:operation:view
audit:access:view
```

### 3.4 后台 — 简历维护

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| RESUME-01 | 简历列表 | 关联所属用户/主体姓名，状态：草稿/已发布 |
| RESUME-02 | 创建简历 | 绑定主体（用户或独立「简历主体」姓名） |
| RESUME-03 | 编辑简历 | 分模块：基本信息、教育、工作经历、**项目（可选）**、技能、自我评价 |
| RESUME-04 | 发布/下架 | 仅「已发布」可被分享链接访问 |
| RESUME-05 | 预览 | 模拟前台展示效果（含头像与项目图） |
| RESUME-06 | 头像上传 | 见 **3.4.1** |
| RESUME-07 | 项目经历（可选） | 见 **3.4.2**；允许 0 条项目记录 |
| RESUME-08 | 项目介绍图上传 | 见 **3.4.2** |
| RESUME-09 | 导出 PDF | 见 **3.4.3**；后台下载，记录操作日志 |

#### 3.4.1 头像上传

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| AVATAR-01 | 上传方式 | `multipart/form-data`；Ant Design `Upload` + 裁剪（可选） |
| AVATAR-02 | 格式与大小 | 仅 `jpg` / `jpeg` / `png` / `webp`；单文件 ≤ 2MB（可配置） |
| AVATAR-03 | 存储 | 写入 `file_asset`，`resume.avatar_url` 指向访问 URL |
| AVATAR-04 | 替换与删除 | 上传新头像后更新引用；删除头像清空 `avatar_url` 并逻辑删除旧文件 |
| AVATAR-05 | 展示 | 后台编辑页、前台分享页、PDF 导出均展示头像；无头像时显示默认占位图 |

#### 3.4.2 项目经历与介绍图（可选模块）

> **可选**：整份简历可以不包含任何项目经历；有项目时，每条项目的介绍图也可为空。

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| PROJ-01 | 项目 CRUD | 支持新增/编辑/删除/排序；字段：项目名、角色、技术栈、起止时间、描述 |
| PROJ-02 | 零项目 | 不填项目不影响发布与分享 |
| PROJ-03 | 介绍图上传 | 每个项目可上传 **0～N 张** 图片；`jpg/png/webp`；单张 ≤ 5MB（可配置） |
| PROJ-04 | 图片管理 | 支持预览、拖拽排序、单张删除 |
| PROJ-05 | 前台展示 | 分享页以缩略图/轮播展示项目介绍图；点击可放大 |
| PROJ-06 | 存储 | 图片元数据存 `resume_project_image`，文件存 `file_asset` |

#### 3.4.3 简历 PDF 导出

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| PDF-01 | 导出入口 | 简历列表与编辑页提供「下载 PDF」按钮 |
| PDF-02 | 内容完整性 | 含基本信息、头像、教育、工作、**项目（含介绍图）**、技能、自我评价 |
| PDF-03 | 文件命名 | `{display_name}-简历-{yyyyMMdd}.pdf` |
| PDF-04 | 响应 | `Content-Type: application/pdf`；`Content-Disposition: attachment` |
| PDF-05 | 权限 | 需 `resume:export-pdf`；写入 `operation_log`（动作 `EXPORT_PDF`） |
| PDF-06 | 草稿 | 草稿状态也可导出（供内部校对）；已发布与草稿内容一致 |

**简历基本信息字段：**

- 姓名、英文名、性别、出生年月、手机、邮箱、现居城市
- 求职意向、工作年限、个人网站/社交链接
- 自我评价（富文本或 Markdown）

**子模块（一对多）：**

- 教育经历：学校、专业、学历、起止时间、描述
- 工作经历：公司、职位、起止时间、工作描述
- **项目经历（可选）**：项目名、角色、技术栈、起止时间、描述、**介绍图片（0～N 张）**
- 技能：技能名、熟练度（1-5 或 初级/中级/高级）

### 3.5 后台 — 分享链接（Token URL）

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| SHARE-01 | 为已发布简历生成链接 | URL 形如：`{前台域名}/r/{resumeId}?token={token}` 或 `/s/{shortCode}` |
| SHARE-02 | 设置有效期 | 绝对过期时间 `expires_at`；过期返回友好页 |
| SHARE-03 | 可选访问次数上限 | `max_views`，超限后 403 |
| SHARE-04 | 吊销链接 | 立即失效 |
| SHARE-05 | 链接列表 | 展示创建人、过期时间、访问次数、状态 |

### 3.6 后台 — 操作/审计日志

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| AUDIT-01 | 记录后台写操作 | 创建/更新/删除用户、角色、简历、分享链接等 |
| AUDIT-02 | 日志字段 | 操作人、时间、模块、动作、目标 ID、请求 IP、User-Agent、变更摘要（JSON diff 可选） |
| AUDIT-03 | 查询与导出 | 按时间、操作人、模块筛选；支持 CSV 导出 |

### 3.7 前台 — 简历访问与访问日志

| 编号 | 需求 | 验收标准 |
|------|------|----------|
| PUB-01 | Token 校验 | 无效/过期/吊销 Token 展示统一错误页 |
| PUB-02 | 简历展示 | 只读；含头像与项目介绍图；样式清晰、移动端适配 |
| PUB-03 | 访问日志 | 每次成功访问写入：分享链接 ID、简历 ID、访问时间、IP、User-Agent、Referer |
| PUB-04 | 防刷（可选） | 同 IP 短时间重复访问可去重统计或限流 |

---

## 4. 核心业务流程

### 4.1 分享链接访问流程

```mermaid
sequenceDiagram
    participant Admin as 后台管理员
    participant API as 后端 API
    participant DB as 数据库
    participant Visitor as 访客
    participant FE as 前台页面

    Admin->>API: 创建分享链接(expires_at, max_views)
    API->>DB: 保存 token_hash, 关联 resume_id
    API-->>Admin: 返回完整 URL

    Visitor->>FE: 打开 URL ?token=xxx
    FE->>API: GET /public/resumes/{id}?token=xxx
    API->>DB: 校验 token、过期、次数、简历已发布
    alt 校验通过
        API->>DB: 写入 access_log, view_count+1
        API-->>FE: 简历 JSON
        FE-->>Visitor: 渲染简历
    else 校验失败
        API-->>FE: 403/404
        FE-->>Visitor: 错误提示页
    end
```

### 4.2 RBAC 鉴权流程

1. 用户登录 → 加载角色 → 合并权限码列表 → 写入 Token 载荷或 Redis。
2. 请求接口 → 网关/中间件校验 Token → 匹配 `@RequirePermission('resume:update')`。
3. 数据权限（若启用）：查询简历时附加 `WHERE owner_id = current_user_id`。

### 4.3 PDF 导出流程

```mermaid
sequenceDiagram
    participant Admin as 后台管理员
    participant API as 后端 API
    participant Storage as 文件存储
    participant PDF as PDF 引擎

    Admin->>API: GET /api/resumes/{id}/export-pdf
    API->>API: 校验 resume:export-pdf 权限
    API->>API: 加载简历全量数据（含项目图 file_id）
    API->>Storage: 读取头像与项目介绍图二进制
    API->>PDF: 渲染 PDF（QuestPDF / HTML 模板）
    API->>API: 写入 operation_log(EXPORT_PDF)
    API-->>Admin: application/pdf 附件下载
```

---

## 5. 表结构设计

> 约定：主键均为 `BIGINT` 自增或雪花 ID；时间字段 `DATETIME(3)`；字符集 `utf8mb4`；软删除字段 `deleted_at`。

### 5.1 ER 关系概览

```
sys_user ──< sys_user_role >── sys_role ──< sys_role_permission >── sys_permission

resume ──< resume_education / resume_work / resume_project / resume_skill
resume_project ──< resume_project_image >── file_asset
resume ──< share_link ──< access_log

file_asset ── 存储头像、项目介绍图等二进制文件元数据
sys_user ──< operation_log
sys_user (optional owner) ── resume
```

### 5.2 系统用户与 RBAC

#### `sys_user` — 系统用户

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | 主键 |
| username | VARCHAR(64) UNIQUE | 登录名 |
| password_hash | VARCHAR(255) | 密码哈希 |
| real_name | VARCHAR(64) | 真实姓名/显示名 |
| email | VARCHAR(128) | 邮箱 |
| phone | VARCHAR(32) | 手机 |
| avatar_url | VARCHAR(512) | 头像 |
| status | TINYINT | 0 禁用 1 启用 |
| last_login_at | DATETIME(3) | 最后登录时间 |
| last_login_ip | VARCHAR(64) | 最后登录 IP |
| login_fail_count | INT | 连续登录失败次数 |
| locked_until | DATETIME(3) | 锁定截止时间 |
| created_by | BIGINT | 创建人 |
| created_at | DATETIME(3) | 创建时间 |
| updated_at | DATETIME(3) | 更新时间 |
| deleted_at | DATETIME(3) | 软删除 |

索引：`idx_username`、`idx_status`、`idx_deleted_at`

#### `sys_role` — 角色

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| code | VARCHAR(64) UNIQUE | 角色编码 |
| name | VARCHAR(64) | 角色名称 |
| description | VARCHAR(255) | 描述 |
| sort_order | INT | 排序 |
| status | TINYINT | 0 禁用 1 启用 |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |
| deleted_at | DATETIME(3) | |

#### `sys_permission` — 权限

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| parent_id | BIGINT | 父权限 ID，0 为根 |
| code | VARCHAR(128) UNIQUE | 权限码，如 `resume:list` |
| name | VARCHAR(64) | 权限名称 |
| type | VARCHAR(16) | MENU / BUTTON / API |
| path | VARCHAR(255) | 前端路由或 API 路径模式 |
| method | VARCHAR(16) | GET/POST/PUT/DELETE，菜单可为空 |
| sort_order | INT | |
| status | TINYINT | |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_parent_id`、`idx_type`

#### `sys_user_role` — 用户角色关联

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| user_id | BIGINT | FK → sys_user.id |
| role_id | BIGINT | FK → sys_role.id |
| created_at | DATETIME(3) | |

唯一索引：`uk_user_role (user_id, role_id)`

#### `sys_role_permission` — 角色权限关联

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| role_id | BIGINT | FK → sys_role.id |
| permission_id | BIGINT | FK → sys_permission.id |
| created_at | DATETIME(3) | |

唯一索引：`uk_role_permission (role_id, permission_id)`

### 5.3 简历业务

#### `resume` — 简历主表

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| owner_user_id | BIGINT | 所属系统用户（可选，用于数据权限） |
| display_name | VARCHAR(64) | 简历展示姓名（可与用户姓名不同） |
| title | VARCHAR(128) | 简历标题，如「张三-Java 开发」 |
| status | VARCHAR(16) | DRAFT / PUBLISHED |
| avatar_file_id | BIGINT | 头像文件 ID，FK → file_asset.id |
| avatar_url | VARCHAR(512) | 头像访问 URL（冗余，便于前台/PDF 直接引用） |
| gender | TINYINT | 0 未知 1 男 2 女 |
| birth_date | DATE | 出生日期 |
| phone | VARCHAR(32) | 联系电话（前台是否展示可配置） |
| email | VARCHAR(128) | 邮箱 |
| city | VARCHAR(64) | 现居城市 |
| job_intention | VARCHAR(128) | 求职意向 |
| work_years | DECIMAL(4,1) | 工作年限 |
| website | VARCHAR(255) | 个人网站 |
| summary | TEXT | 自我评价 |
| published_at | DATETIME(3) | 发布时间 |
| created_by | BIGINT | 创建人 |
| updated_by | BIGINT | 最后修改人 |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |
| deleted_at | DATETIME(3) | |

索引：`idx_owner_user_id`、`idx_status`、`idx_display_name`

#### `resume_education` — 教育经历

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| resume_id | BIGINT | FK |
| school | VARCHAR(128) | 学校 |
| major | VARCHAR(128) | 专业 |
| degree | VARCHAR(32) | 学历：高中/专科/本科/硕士/博士 |
| start_date | DATE | 开始 |
| end_date | DATE | 结束，空表示至今 |
| description | TEXT | 描述 |
| sort_order | INT | 排序，越小越靠前 |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_resume_id`

#### `resume_work` — 工作经历

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| resume_id | BIGINT | FK |
| company | VARCHAR(128) | 公司 |
| position | VARCHAR(128) | 职位 |
| start_date | DATE | |
| end_date | DATE | |
| description | TEXT | 工作内容 |
| sort_order | INT | |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_resume_id`

#### `resume_project` — 项目经历（可选，0～N 条）

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| resume_id | BIGINT | FK |
| name | VARCHAR(128) | 项目名称 |
| role | VARCHAR(64) | 担任角色 |
| tech_stack | VARCHAR(255) | 技术栈，逗号分隔或 JSON |
| start_date | DATE | 可空 |
| end_date | DATE | 可空 |
| description | TEXT | 项目描述 |
| sort_order | INT | 排序，越小越靠前 |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_resume_id`

#### `resume_project_image` — 项目介绍图

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| project_id | BIGINT | FK → resume_project.id |
| file_id | BIGINT | FK → file_asset.id |
| caption | VARCHAR(255) | 图片说明（可选） |
| sort_order | INT | 同项目内排序 |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_project_id`、`idx_file_id`

#### `file_asset` — 文件资源（头像、项目图等）

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| storage_key | VARCHAR(512) | 对象存储键或相对路径，唯一 |
| original_name | VARCHAR(255) | 原始文件名 |
| content_type | VARCHAR(128) | MIME，如 `image/png` |
| file_size | BIGINT | 字节数 |
| file_category | VARCHAR(32) | `AVATAR` / `PROJECT_IMAGE` |
| url | VARCHAR(512) | 对外访问 URL（可由存储服务生成） |
| uploaded_by | BIGINT | 上传人 |
| created_at | DATETIME(3) | |
| deleted_at | DATETIME(3) | 软删除 |

索引：`uk_storage_key`、`idx_file_category`、`idx_deleted_at`

#### `resume_skill` — 技能

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| resume_id | BIGINT | FK |
| name | VARCHAR(64) | 技能名称 |
| level | TINYINT | 1-5 或映射初级/中级/高级 |
| sort_order | INT | |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_resume_id`

### 5.4 分享与访问

#### `share_link` — 分享链接

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| resume_id | BIGINT | FK → resume.id |
| token_hash | VARCHAR(128) | 分享 Token 的 SHA-256 等哈希，**不存明文** |
| short_code | VARCHAR(16) UNIQUE | 可选短码，用于短 URL |
| expires_at | DATETIME(3) | 过期时间，NULL 表示永不过期（不推荐） |
| max_views | INT | 最大访问次数，NULL 不限 |
| view_count | INT | 已访问次数 |
| status | VARCHAR(16) | ACTIVE / REVOKED / EXPIRED |
| created_by | BIGINT | 创建人 |
| revoked_at | DATETIME(3) | 吊销时间 |
| revoked_by | BIGINT | 吊销人 |
| created_at | DATETIME(3) | |
| updated_at | DATETIME(3) | |

索引：`idx_resume_id`、`idx_token_hash`、`idx_short_code`、`idx_status_expires`

#### `access_log` — 前台访问日志

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| share_link_id | BIGINT | FK，可为空（若直链改造） |
| resume_id | BIGINT | FK |
| access_time | DATETIME(3) | 访问时间 |
| ip_address | VARCHAR(64) | 客户端 IP（兼容 IPv6） |
| user_agent | VARCHAR(512) | UA |
| referer | VARCHAR(512) | 来源页 |
| country | VARCHAR(64) | 可选，IP 解析地理 |
| region | VARCHAR(64) | 可选 |
| city | VARCHAR(64) | 可选 |
| request_id | VARCHAR(64) | 链路追踪 ID |

索引：`idx_share_link_id`、`idx_resume_id`、`idx_access_time`、`idx_ip_address`

### 5.5 审计日志

#### `operation_log` — 操作审计日志

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| user_id | BIGINT | 操作人，系统任务可为 0 |
| username | VARCHAR(64) | 冗余用户名，防用户删除后无法追溯 |
| module | VARCHAR(64) | 模块：USER / ROLE / RESUME / SHARE_LINK |
| action | VARCHAR(32) | CREATE / UPDATE / DELETE / PUBLISH / REVOKE / LOGIN / EXPORT_PDF / UPLOAD |
| target_type | VARCHAR(64) | 目标类型 |
| target_id | BIGINT | 目标 ID |
| description | VARCHAR(512) | 人类可读描述 |
| request_method | VARCHAR(16) | HTTP 方法 |
| request_url | VARCHAR(512) | 请求路径 |
| request_body | TEXT | 脱敏后的请求体 |
| response_code | INT | HTTP 状态码 |
| ip_address | VARCHAR(64) | |
| user_agent | VARCHAR(512) | |
| duration_ms | INT | 耗时 |
| created_at | DATETIME(3) | |

索引：`idx_user_id`、`idx_module_action`、`idx_target`、`idx_created_at`

### 5.6 系统配置（可选）

#### `sys_config` — 系统配置

| 字段 | 类型 | 说明 |
|------|------|------|
| id | BIGINT PK | |
| config_key | VARCHAR(64) UNIQUE | 如 `share.default_expire_days` |
| config_value | TEXT | 值 |
| description | VARCHAR(255) | |
| updated_by | BIGINT | |
| updated_at | DATETIME(3) | |

**建议预置配置项：**

| config_key | 默认值 | 说明 |
|------------|--------|------|
| share.default_expire_days | 7 | 分享链接默认有效天数 |
| auth.max_login_fail | 5 | 最大登录失败次数 |
| auth.lock_minutes | 30 | 锁定时长（分钟） |
| access.log.retention_days | 180 | 访问日志保留天数 |
| upload.max_avatar_mb | 2 | 头像大小上限 MB |
| upload.max_project_image_mb | 5 | 单张项目介绍图上限 MB |
| upload.max_project_images | 10 | 单个项目最多介绍图张数 |
| storage.provider | local | 存储驱动：`local` / `s3` / `oss` 等 |

---

## 6. API 接口清单（概要）

### 6.1 认证

| 方法 | 路径 | 说明 |
|------|------|------|
| POST | /api/auth/login | 登录 |
| POST | /api/auth/logout | 登出 |
| POST | /api/auth/refresh | 刷新 Token |
| GET | /api/auth/me | 当前用户信息与权限 |
| PUT | /api/auth/password | 修改密码 |

### 6.2 用户 / 角色 / 权限

| 方法 | 路径 | 权限码 |
|------|------|--------|
| GET/POST | /api/users | system:user:list / create |
| PUT/DELETE | /api/users/{id} | system:user:update / delete |
| GET/POST | /api/roles | system:role:* |
| PUT | /api/roles/{id}/permissions | system:role:assign-permission |
| GET | /api/permissions/tree | system:permission:list |

### 6.3 简历

| 方法 | 路径 | 权限码 |
|------|------|--------|
| GET/POST | /api/resumes | resume:list / create |
| GET/PUT/DELETE | /api/resumes/{id} | resume:update / delete |
| POST | /api/resumes/{id}/publish | resume:publish |
| POST | /api/resumes/{id}/avatar | resume:update；`multipart/form-data` |
| DELETE | /api/resumes/{id}/avatar | resume:update |
| GET | /api/resumes/{id}/export-pdf | resume:export-pdf；返回 PDF 文件流 |

### 6.3.1 项目经历与介绍图

| 方法 | 路径 | 权限码 |
|------|------|--------|
| GET/POST | /api/resumes/{resumeId}/projects | resume:project:create |
| GET/PUT/DELETE | /api/resumes/{resumeId}/projects/{projectId} | resume:project:update / delete |
| POST | /api/resumes/{resumeId}/projects/{projectId}/images | file:upload；`multipart/form-data`，支持多文件 |
| PUT | /api/projects/{projectId}/images/order | resume:project:update；批量更新排序 |
| DELETE | /api/project-images/{imageId} | file:delete |

### 6.3.2 文件访问

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/files/{fileId} | 鉴权下载或签名 URL 跳转（头像/项目图） |

### 6.4 分享链接

| 方法 | 路径 | 权限码 |
|------|------|--------|
| GET/POST | /api/resumes/{id}/share-links | share:link:list / create |
| POST | /api/share-links/{id}/revoke | share:link:revoke |

### 6.5 日志

| 方法 | 路径 | 权限码 |
|------|------|--------|
| GET | /api/audit/operations | audit:operation:view |
| GET | /api/audit/access | audit:access:view |

### 6.6 前台公开（无需登录）

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/public/resumes/{id} | Query: `token`，返回简历展示数据 |

---

## 7. 页面清单

### 7.1 后台（React + Ant Design）

| 页面 | 说明 |
|------|------|
| 登录页 | Ant Design `Form` + `Input.Password` |
| 仪表盘 | 简历数、活跃分享链接数、近 7 日访问量 |
| 用户管理 | 列表 + 表单 |
| 角色管理 | 列表 + 权限树勾选 |
| 权限管理 | 树形维护（超管） |
| 简历列表 | 行操作含「下载 PDF」 |
| 简历编辑 | 分 Tab：基本信息（含头像 Upload）/ 教育 / 工作 / **项目（可选，含介绍图 Upload）** / 技能；操作栏含「下载 PDF」 |
| 分享链接管理 | 可按简历筛选 |
| 操作日志 | |
| 访问日志 | |
| 个人中心 | 改密、头像 |

### 7.2 前台（React + Ant Design）

| 页面 | 说明 |
|------|------|
| 简历展示页 | `/r/{resumeId}?token=xxx`；展示头像、项目介绍图（轮播/网格）；移动端适配 |
| 链接失效页 | Token 过期、吊销、次数用尽 |
| 404 | 简历不存在或未发布 |

---

## 8. 安全与隐私

1. **分享 Token**：生成 32+ 字节随机串，仅首次展示明文；库内保存 `SHA-256(token)`。
2. **敏感字段**：手机号、邮箱在前台是否展示由简历级开关控制（可扩展 `resume.show_phone`、`show_email`）。
3. **HTTPS**：生产环境强制 HTTPS。
4. **CORS**：前台域名与后台 API 域名分离时白名单配置。
5. **日志脱敏**：操作日志中密码、Token 字段打码。
6. **隐私告知**：分享页 footer 注明「本次访问将被记录 IP 用于安全审计」。
7. **文件上传安全**：校验扩展名与 MIME；限制大小；禁止可执行文件；文件名使用随机 `storage_key`，不使用用户原始文件名落盘。
8. **PDF 导出**：生成时内嵌图片使用存储服务读取，避免 SSRF（禁止用户传入任意 URL）。

---

## 9. 里程碑建议

| 阶段 | 周期（参考） | 交付物 |
|------|--------------|--------|
| M1 | 1 周 | .NET 10 解决方案骨架、EF Core 迁移与 Seed、JWT 登录、RBAC、React + Ant Design 后台框架 |
| M2 | 1 周 | 简历 CRUD、头像上传、项目经历与介绍图、发布、后台编辑页 |
| M3 | 0.5 周 | 分享链接、前台展示页（含项目图）、访问日志 |
| M4 | 0.5 周 | PDF 导出、操作审计、仪表盘、联调与部署文档 |

---

## 10. 待确认问题

请在开发前与业务方确认：

1. **一个系统用户是否对应多份简历？** 当前设计为一对多（`resume.owner_user_id`）。
2. **简历主体是否必须关联系统用户？** 若 HR 代填外部候选人，可仅填 `display_name` 而不建账号。
3. **分享链接是否需要密码二次保护？** MVP 仅 Token；二期可加 `share_password_hash`。
4. **前台 URL 域名**是否与后台同域？影响 Cookie 与 CORS 策略。
5. **数据库选型**：MySQL 还是 PostgreSQL（EF Core Provider 二选一）。

---

## 11. 修订记录

| 版本 | 日期 | 作者 | 说明 |
|------|------|------|------|
| v1.2 | 2026-06-22 | — | 新增：头像上传、项目经历（可选）及介绍图、简历 PDF 导出；补充 `file_asset`、`resume_project_image` 表 |
| v1.1 | 2026-06-22 | — | 确定技术栈：.NET 10 + EF Core、React + Ant Design；补充默认超管种子数据 |
| v1.0 | 2026-06-22 | — | 初稿：需求整理、补充项、表结构、API 与页面概要 |
