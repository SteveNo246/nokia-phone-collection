#!/usr/bin/env python3
"""
诺基亚手机收藏数据库迁移工具
将 Access 数据库（.accdb）转换为 HomeBox 兼容的 CSV 格式 + 固件库 JSON

用法:
    python3 migrate_access_to_homebox.py <access_db_path> [--output-dir ./output]

输出:
    - nokia_phones.csv        : HomeBox 标准导入 CSV
    - lumia_firmware.json     : 固件库数据（JSON格式，供后续API使用）
    - migration_report.txt    : 迁移统计报告
"""

import csv
import json
import os
import subprocess
import sys
from datetime import datetime
from pathlib import Path


def run_mdb_export(db_path: str, table_name: str) -> list[dict]:
    """使用 mdb-export 导出表数据为 CSV 格式"""
    cmd = ["mdb-export", db_path, table_name]
    result = subprocess.run(cmd, capture_output=True, text=True)
    if result.returncode != 0:
        print(f"错误: 导出表 {table_name} 失败: {result.stderr}")
        return []

    lines = result.stdout.strip().split("\n")
    if len(lines) < 2:
        return []

    reader = csv.DictReader(lines)
    return list(reader)


def bool_field(value: str) -> bool:
    """Access Boolean 字段在 mdb-export 中输出为 0/1"""
    return value.strip() in ("1", "True", "true", "Yes")


def clean_str(value: str | None) -> str:
    if value is None:
        return ""
    return value.strip()


def migrate_phones(rows: list[dict]) -> list[dict]:
    """将主数据行转换为 HomeBox CSV 格式"""
    homebox_rows = []

    for row in rows:
        model = clean_str(row.get("型号", ""))
        if not model or model in ("", "-"):
            continue

        rm = clean_str(row.get("RM", ""))
        code = clean_str(row.get("Code", ""))
        os_name = clean_str(row.get("操作系统", ""))
        os_ver = clean_str(row.get("系统版本", ""))
        fw_ver = clean_str(row.get("固件版本", ""))
        imei1 = clean_str(row.get("IMEI 1", ""))
        imei2 = clean_str(row.get("IMEI 2", ""))
        notes = clean_str(row.get("备注", ""))
        color = clean_str(row.get("颜色", ""))
        codename = clean_str(row.get("代号", ""))

        is_engineering = bool_field(row.get("工程机", "0"))
        is_dead = bool_field(row.get("不可开机", "0"))
        has_box = bool_field(row.get("带盒子", "0"))
        is_scrapped = bool_field(row.get("废案", "0"))

        # 构建标签
        tags = []
        if color:
            tags.append(color)
        if is_engineering:
            tags.append("工程机")
        if is_dead:
            tags.append("不可开机")
        if has_box:
            tags.append("带盒子")
        if is_scrapped:
            tags.append("废案")
        if os_name:
            tags.append(os_name)

        # 构建自定义字段（HomeBox 支持通过 API 创建，CSV 导入后手动添加或通过脚本）
        custom_fields = {}
        if code:
            custom_fields["产品代码"] = code
        if os_ver:
            custom_fields["系统版本"] = os_ver
        if fw_ver:
            custom_fields["固件版本"] = fw_ver
        if imei2:
            custom_fields["IMEI2"] = imei2
        if codename:
            custom_fields["代号"] = codename

        # 扩展备注
        extra_notes = []
        if notes:
            extra_notes.append(notes)
        for k, v in custom_fields.items():
            extra_notes.append(f"{k}: {v}")

        hb_row = {
            "HB.name": model,
            "HB.model_number": rm,
            "HB.serial_number": imei1,
            "HB.manufacturer": "Nokia",
            "HB.description": f"Nokia {model}" + (f" ({rm})" if rm else ""),
            "HB.notes": "; ".join(extra_notes) if extra_notes else "",
            "HB.quantity": 1,
            "HB.insured": str(is_engineering).lower(),
            "HB.tags": "; ".join(tags),
            "HB.import_ref": f"NOKIA-{row.get('ID', '')}",
            "HB.purchase_price": 0,
            "HB.archived": str(is_scrapped).lower(),
        }

        homebox_rows.append(hb_row)

    return homebox_rows


def migrate_firmware(rows: list[dict]) -> list[dict]:
    """转换 lumiafirmware 表数据"""
    firmware_list = []
    for row in rows:
        fw_type = clean_str(row.get("Type", ""))
        fw_code = clean_str(row.get("Code", ""))
        fw_desc = clean_str(row.get("Description", ""))

        if not fw_type and not fw_code:
            continue

        firmware_list.append({
            "id": int(row.get("ID", 0)),
            "type": fw_type,
            "code": fw_code,
            "description": fw_desc,
        })

    return firmware_list


def write_csv(rows: list[dict], output_path: str):
    """写入 HomeBox 兼容 CSV"""
    if not rows:
        print("警告: 没有数据可写入 CSV")
        return

    fieldnames = [
        "HB.import_ref", "HB.name", "HB.description", "HB.model_number",
        "HB.serial_number", "HB.manufacturer", "HB.notes", "HB.quantity",
        "HB.insured", "HB.tags", "HB.purchase_price", "HB.archived",
    ]

    with open(output_path, "w", newline="", encoding="utf-8-sig") as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)

    print(f"✓ CSV 已写入: {output_path} ({len(rows)} 条记录)")


def write_json(data: list[dict], output_path: str):
    """写入 JSON 文件"""
    with open(output_path, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
    print(f"✓ JSON 已写入: {output_path} ({len(data)} 条记录)")


def write_report(phones_count: int, firmware_count: int, output_dir: str, db_path: str):
    """生成迁移报告"""
    report = f"""诺基亚手机收藏数据库迁移报告
{'='*50}
生成时间: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}
源数据库: {db_path}
输出目录: {output_dir}

迁移统计:
  - 手机主数据: {phones_count} 条 → nokia_phones.csv
  - Lumia固件库: {firmware_count} 条 → lumia_firmware.json

字段映射说明:
  型号         → HB.name
  RM           → HB.model_number
  IMEI 1       → HB.serial_number
  Code/系统版本/固件版本/IMEI2/代号 → HB.notes (键值对格式)
  颜色/工程机/不可开机/带盒子/废案/OS → HB.tags
  备注         → HB.notes
  废案         → HB.archived
  工程机       → HB.insured (复用字段)

后续步骤:
  1. 启动 HomeBox 实例
  2. 在 HomeBox 中使用「导入 CSV」功能导入 nokia_phones.csv
  3. 固件库数据需通过自定义 API 或页面加载
  4. 建议为手机收藏创建专用标签和位置分类

注意事项:
  - HB.insured 被复用为「工程机」标记，如需保险字段请另行处理
  - 自定义字段（产品代码、系统版本等）暂存入备注，
    可在 HomeBox 中创建 Entity Field 后通过 API 更新
  - import_ref 格式为 NOKIA-{{原ID}}，用于去重和更新
"""
    report_path = os.path.join(output_dir, "migration_report.txt")
    with open(report_path, "w", encoding="utf-8") as f:
        f.write(report)
    print(f"✓ 报告已写入: {report_path}")


def main():
    if len(sys.argv) < 2:
        print(f"用法: {sys.argv[0]} <access_db_path> [--output-dir ./output]")
        sys.exit(1)

    db_path = sys.argv[1]
    output_dir = "./output"

    for i, arg in enumerate(sys.argv):
        if arg == "--output-dir" and i + 1 < len(sys.argv):
            output_dir = sys.argv[i + 1]

    if not os.path.exists(db_path):
        print(f"错误: 数据库文件不存在: {db_path}")
        sys.exit(1)

    os.makedirs(output_dir, exist_ok=True)

    print(f"正在读取数据库: {db_path}")
    print("-" * 40)

    # 导出主数据
    print("导出主数据表...")
    phone_rows = run_mdb_export(db_path, "主数据")
    print(f"  读取到 {len(phone_rows)} 条手机记录")

    # 导出固件数据
    print("导出 lumiafirmware 表...")
    firmware_rows = run_mdb_export(db_path, "lumiafirmware")
    print(f"  读取到 {len(firmware_rows)} 条固件记录")

    print("-" * 40)

    # 转换并写入
    phones_csv = migrate_phones(phone_rows)
    write_csv(phones_csv, os.path.join(output_dir, "nokia_phones.csv"))

    firmware_json = migrate_firmware(firmware_rows)
    write_json(firmware_json, os.path.join(output_dir, "lumia_firmware.json"))

    write_report(len(phones_csv), len(firmware_json), output_dir, db_path)

    print("\n迁移完成!")


if __name__ == "__main__":
    main()
