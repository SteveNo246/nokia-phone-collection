#!/usr/bin/env python3
"""
种子数据导入脚本
将 nokia_phones.csv 和 lumia_firmware.json 导入到 WinUI 3 应用的 SQLite 数据库中

用法:
    python3 seed_database.py --csv nokia_phones.csv --json lumia_firmware.json [--db phones.db]
"""

import argparse
import csv
import json
import os
import sqlite3
from datetime import datetime


def create_tables(conn):
    conn.executescript("""
        CREATE TABLE IF NOT EXISTS Phones (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Model TEXT NOT NULL,
            RmNumber TEXT,
            ProductCode TEXT,
            OperatingSystem TEXT,
            OsVersion TEXT,
            FirmwareVersion TEXT,
            IsEngineering INTEGER DEFAULT 0,
            Imei1 TEXT,
            Imei2 TEXT,
            Notes TEXT,
            IsDead INTEGER DEFAULT 0,
            HasBox INTEGER DEFAULT 0,
            IsScrapped INTEGER DEFAULT 0,
            Color TEXT,
            Codename TEXT,
            CreatedAt TEXT,
            UpdatedAt TEXT
        );
        CREATE INDEX IF NOT EXISTS idx_phones_model ON Phones(Model);
        CREATE INDEX IF NOT EXISTS idx_phones_rm ON Phones(RmNumber);
        CREATE INDEX IF NOT EXISTS idx_phones_os ON Phones(OperatingSystem);

        CREATE TABLE IF NOT EXISTS FirmwareEntries (
            Id INTEGER PRIMARY KEY,
            Type TEXT NOT NULL,
            Code TEXT NOT NULL,
            Description TEXT
        );
        CREATE INDEX IF NOT EXISTS idx_firmware_type ON FirmwareEntries(Type);
    """)


def import_csv(conn, csv_path):
    now = datetime.utcnow().isoformat()
    count = 0

    with open(csv_path, 'r', encoding='utf-8-sig') as f:
        reader = csv.DictReader(f)
        for row in reader:
            name = (row.get('HB.name') or '').strip()
            if not name:
                continue

            tags = row.get('HB.tags', '')
            notes_raw = row.get('HB.notes', '')

            # Parse custom fields from notes
            product_code = os_version = fw_version = imei2 = codename = None
            clean_notes = []
            if notes_raw:
                for part in notes_raw.split(';'):
                    kv = part.strip().split(':', 1)
                    if len(kv) == 2:
                        k, v = kv[0].strip(), kv[1].strip()
                        if k == '产品代码': product_code = v
                        elif k == '系统版本': os_version = v
                        elif k == '固件版本': fw_version = v
                        elif k == 'IMEI2': imei2 = v
                        elif k == '代号': codename = v
                        else: clean_notes.append(part.strip())
                    else:
                        clean_notes.append(part.strip())

            os_name = None
            if 'S30+' in tags: os_name = 'S30+'
            elif 'YunOS' in tags: os_name = 'YunOS'
            elif 'Android' in tags: os_name = 'Android GAFP'

            conn.execute("""
                INSERT INTO Phones (Model, RmNumber, ProductCode, OperatingSystem, OsVersion,
                    FirmwareVersion, IsEngineering, Imei1, Imei2, Notes, IsDead, HasBox,
                    IsScrapped, Color, Codename, CreatedAt, UpdatedAt)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
            """, (
                name,
                (row.get('HB.model_number') or '').strip() or None,
                product_code,
                os_name,
                os_version,
                fw_version,
                1 if row.get('HB.insured', '').lower() == 'true' else 0,
                (row.get('HB.serial_number') or '').strip() or None,
                imei2,
                '; '.join(n for n in clean_notes if n) or None,
                1 if '不可开机' in tags else 0,
                1 if '带盒子' in tags else 0,
                1 if row.get('HB.archived', '').lower() == 'true' else 0,
                next((t for t in tags.split('; ') if t and t not in ('工程机','不可开机','带盒子','废案','S30+','YunOS','Android GAFP')), None),
                codename,
                now, now
            ))
            count += 1

    conn.commit()
    print(f"✓ 导入 {count} 条手机记录")


def import_json(conn, json_path):
    with open(json_path, 'r', encoding='utf-8') as f:
        firmware_list = json.load(f)

    for fw in firmware_list:
        conn.execute("""
            INSERT OR REPLACE INTO FirmwareEntries (Id, Type, Code, Description)
            VALUES (?, ?, ?, ?)
        """, (fw['id'], fw['type'], fw['code'], fw.get('description')))

    conn.commit()
    print(f"✓ 导入 {len(firmware_list)} 条固件记录")


def main():
    parser = argparse.ArgumentParser(description="种子数据导入到 SQLite")
    parser.add_argument('--csv', required=True, help='nokia_phones.csv 路径')
    parser.add_argument('--json', required=True, help='lumia_firmware.json 路径')
    parser.add_argument('--db', default='phones.db', help='SQLite 数据库路径')
    args = parser.parse_args()

    conn = sqlite3.connect(args.db)
    create_tables(conn)

    if os.path.exists(args.csv):
        import_csv(conn, args.csv)
    else:
        print(f"⚠ CSV 文件不存在: {args.csv}")

    if os.path.exists(args.json):
        import_json(conn, args.json)
    else:
        print(f"⚠ JSON 文件不存在: {args.json}")

    conn.close()
    print(f"\n数据库已保存: {args.db}")


if __name__ == '__main__':
    main()
