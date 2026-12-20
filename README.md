# 📱 Nokia Phone Collection Manager

A self-hosted inventory management system tailored for **Nokia/Lumia phone collectors**, built as a fork of [HomeBox](https://github.com/sysadminsmedia/homebox).

Manage your phone collection with detailed specs, browse a built-in firmware database, and access everything from any device via a responsive PWA.

## ✨ Features

- **Phone Inventory** — Track model, RM number, IMEI, OS, firmware version, engineering status, and more
- **Lumia Firmware Database** — 7,900+ firmware entries searchable by RM type, code, or description
- **Collection Dashboard** — Statistics overview: engineering units, dead units, boxed units, scrapped units, OS distribution
- **CSV Import/Export** — Migrate from Microsoft Access databases using the included migration script
- **PWA Support** — Add to home screen on mobile, no app install needed
- **Backup & Sync** — API-driven backup/restore with OneDrive directory sync support
- **Multi-language** — Full Chinese (Simplified) localization with English fallback
- **Self-hosted** — Your data stays on your machine, no cloud dependency

## 🚀 Quick Start

### Docker (Recommended)

```bash
git clone https://github.com/SteveNo246/nokia-phone-collection.git
cd nokia-phone-collection
docker compose -f docker-compose.nokia.yml up -d --build
```

Visit **http://localhost:7745** and register your first account.

### Import Your Data

```bash
# Convert Access DB to HomeBox CSV
python3 scripts/migrate_access_to_homebox.py /path/to/your_database.accdb --output-dir ./migration_output

# Then in the web UI: Collection → Tools → Import CSV → select nokia_phones.csv
```

## 📂 Project Structure

```
├── backend/                          # Go backend (HomeBox core)
├── frontend/                         # Nuxt.js 3 frontend
│   ├── pages/firmware.vue            # ✨ Firmware database page
│   ├── public/firmware-data.json     # ✨ 7,900 firmware entries
│   └── locales/zh-CN.json           # ✨ Extended Chinese i18n
├── scripts/
│   ├── migrate_access_to_homebox.py  # Access → CSV migration tool
│   └── sync_homebox.py              # Backup & sync utility
├── docker-compose.nokia.yml          # Production deployment config
└── DEPLOY.md                         # Full deployment guide
```

## 🔄 Sync Options

| Method | Best For | Setup |
|--------|----------|-------|
| **Web Service** (recommended) | Multi-device real-time access | Run Docker on one PC/NAS, all devices browse the same URL |
| **OneDrive Backup** | Offline backup + file sync | Use `sync_homebox.py export` to save backups to OneDrive folder |
| **Syncthing** | P2P real-time sync | Sync the `./data` volume between devices |

## 🛠 Tech Stack

- **Backend:** Go 1.27 · Ent ORM · SQLite
- **Frontend:** Nuxt.js 3 · Vue 3 · Tailwind CSS · shadcn-vue
- **PWA:** @vite-pwa/nuxt · Workbox
- **Deployment:** Docker · docker-compose

## 📋 Field Mapping (Access → HomeBox)

| Access Field | HomeBox Field | Notes |
|-------------|--------------|-------|
| 型号 (Model) | `name` | Item name |
| RM | `model_number` | e.g. TA-1507 |
| IMEI 1 | `serial_number` | Primary identifier |
| Code / OS Version / FW Version / IMEI2 / Codename | `notes` | Key-value pairs |
| Color / Engineering / Dead / Boxed / Scrapped / OS | `tags` | Auto-created labels |
| 废案 (Scrapped) | `archived` | Archive flag |
| 工程机 (Engineering) | `insured` | Repurposed boolean field |

## 🙏 Acknowledgments

This project is a customized fork of [HomeBox](https://github.com/sysadminsmedia/homebox) by sysadminsmedia. All core inventory functionality is courtesy of the HomeBox team.

## 📄 License

[AGPL-3.0](LICENSE) — inherited from HomeBox.
