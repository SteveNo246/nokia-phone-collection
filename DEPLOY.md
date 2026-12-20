# 诺基亚手机收藏管理系统 — 部署与使用指南

基于 [HomeBox](https://github.com/sysadminsmedia/homebox) 二次开发的诺基亚/Lumia 手机收藏管理工具。

## 功能特性

- 📱 **手机库存管理**：型号、RM编号、IMEI、操作系统、固件版本等完整字段
- 🔧 **Lumia 固件库**：7900条固件参考数据，支持搜索和按型号筛选
- 📊 **收藏统计面板**：工程机/不可开机/带盒子/废案等分类统计
- 🏷️ **标签系统**：颜色、状态、操作系统自动分类
- 📤 **CSV导入/导出**：兼容 HomeBox 标准格式
- 💾 **备份同步**：API驱动的自动备份，支持 OneDrive 目录同步
- 📲 **PWA支持**：手机添加到主屏幕即可使用，无需安装App

## 快速开始

### 方式一：Docker 部署（推荐）

```bash
# 1. 克隆项目
git clone <this-repo> nokia-phone-collection
cd nokia-phone-collection

# 2. 启动服务
docker compose -f docker-compose.nokia.yml up -d --build

# 3. 访问 http://localhost:7745
# 首次访问需注册账号
```

### 方式二：本地开发运行

```bash
# 后端
cd backend
go run ./app/api/main.go

# 前端（另一个终端）
cd frontend
pnpm install
pnpm dev
# 访问 http://localhost:3000
```

## 数据迁移

将 Access 数据库中的手机数据导入系统：

```bash
# 1. 运行迁移脚本生成 CSV
python3 scripts/migrate_access_to_homebox.py /path/to/诺基亚数据库.accdb --output-dir ./migration_output

# 2. 在 HomeBox Web 界面中：
#    集合 → 工具 → 导入 CSV → 选择 migration_output/nokia_phones.csv
```

### 字段映射

| Access 字段 | HomeBox 字段 | 说明 |
|------------|-------------|------|
| 型号 | name | 物品名称 |
| RM | model_number | 型号编号 |
| IMEI 1 | serial_number | 序列号 |
| Code/系统版本/固件版本/IMEI2/代号 | notes | 以键值对格式存入备注 |
| 颜色/工程机/不可开机/带盒子/废案/OS | tags | 自动创建标签 |
| 废案=true | archived | 归档标记 |
| 工程机=true | insured | 复用保险字段 |

## 同步方案

### 方案 A：Web 服务模式（推荐）

在一台 PC/NAS 上运行 Docker，所有设备通过浏览器访问同一地址。

- PC：直接浏览器访问 `http://服务器IP:7745`
- 手机：浏览器访问同一地址，或"添加到主屏幕"作为 PWA 使用
- 优点：零配置、实时同步、无冲突

### 方案 B：OneDrive 备份同步

使用同步脚本定期导出备份到 OneDrive 目录：

```bash
# 设置环境变量
export HOMEBOX_URL=http://localhost:7745
export HOMEBOX_TOKEN=你的API密钥  # 在 用户设置 → API密钥 中创建
export HOMEBOX_SYNC_DIR=/path/to/OneDrive/HomeBox

# 导出备份
python3 scripts/sync_homebox.py export

# 列出历史备份
python3 scripts/sync_homebox.py list

# 从备份恢复（目标集合必须为空）
python3 scripts/sync_homebox.py import --input /path/to/backup.zip
```

可将 export 命令加入 crontab 实现定时自动备份：
```bash
# 每天凌晨3点自动备份
0 3 * * * HOMEBOX_URL=http://localhost:7745 HOMEBOX_TOKEN=xxx HOMEBOX_SYNC_DIR=/OneDrive/HomeBox python3 /path/to/sync_homebox.py export >> /var/log/homebox-sync.log 2>&1
```

## 项目结构

```
nokia-phone-collection/
├── backend/                    # Go 后端（原版 HomeBox）
├── frontend/                   # Nuxt.js 前端
│   ├── pages/firmware.vue      # ✨ 新增：固件库页面
│   ├── public/firmware-data.json  # ✨ 新增：固件数据
│   └── locales/zh-CN.json      # ✨ 修改：中文翻译扩展
├── scripts/
│   ├── migrate_access_to_homebox.py  # Access→CSV 迁移工具
│   └── sync_homebox.py               # 备份同步工具
├── migration_output/           # 迁移产出
│   ├── nokia_phones.csv        # 271条手机记录
│   └── lumia_firmware.json     # 7900条固件记录
├── docker-compose.nokia.yml    # Docker 部署配置
└── DEPLOY.md                   # 本文档
```

## 技术栈

- **后端**：Go 1.27 + Ent ORM + SQLite
- **前端**：Nuxt.js 3 + Vue 3 + Tailwind CSS + shadcn-vue
- **PWA**：@vite-pwa/nuxt + Workbox
- **部署**：Docker + docker-compose

## 许可证

AGPL-3.0（继承自 HomeBox）
