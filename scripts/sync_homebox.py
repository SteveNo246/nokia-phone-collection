#!/usr/bin/env python3
"""
HomeBox 数据库同步工具
通过 HomeBox API 导出/导入数据，支持 OneDrive/本地文件同步

用法:
    # 从 HomeBox 导出备份到本地/OneDrive目录
    python3 sync_homebox.py export --url http://localhost:7745 --token YOUR_API_TOKEN --output /path/to/OneDrive/HomeBox/

    # 从本地/OneDrive目录恢复到 HomeBox
    python3 sync_homebox.py import --url http://localhost:7745 --token YOUR_API_TOKEN --input /path/to/OneDrive/HomeBox/latest.zip

    # 列出远程备份
    python3 sync_homebox.py list --url http://localhost:7745 --token YOUR_API_TOKEN

环境变量:
    HOMEBOX_URL     : HomeBox 服务地址 (默认 http://localhost:7745)
    HOMEBOX_TOKEN   : API Token
    HOMEBOX_SYNC_DIR: 同步目录路径
"""

import argparse
import json
import os
import sys
import time
from datetime import datetime
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.error import HTTPError


def api_request(url: str, token: str, method: str = "GET", data=None):
    """发送 API 请求"""
    headers = {
        "Authorization": f"Bearer {token}",
        "Accept": "application/json",
    }
    if data is not None:
        headers["Content-Type"] = "application/json"

    req = Request(url, method=method, headers=headers)
    if data is not None:
        req.data = json.dumps(data).encode("utf-8")

    try:
        with urlopen(req, timeout=120) as resp:
            content_type = resp.headers.get("Content-Type", "")
            body = resp.read()
            if "json" in content_type:
                return json.loads(body)
            return body
    except HTTPError as e:
        print(f"API 错误 {e.code}: {e.reason}")
        body = e.read().decode("utf-8", errors="replace")
        print(f"响应: {body[:500]}")
        sys.exit(1)


def download_file(url: str, token: str, output_path: str):
    """下载文件"""
    headers = {"Authorization": f"Bearer {token}"}
    req = Request(url, headers=headers)
    with urlopen(req, timeout=300) as resp:
        total = int(resp.headers.get("Content-Length", 0))
        downloaded = 0
        with open(output_path, "wb") as f:
            while True:
                chunk = resp.read(8192)
                if not chunk:
                    break
                f.write(chunk)
                downloaded += len(chunk)
                if total > 0:
                    pct = downloaded * 100 // total
                    print(f"\r下载进度: {pct}% ({downloaded}/{total} bytes)", end="", flush=True)
    print()


def cmd_export(args):
    """导出备份"""
    base_url = args.url.rstrip("/")
    token = args.token
    output_dir = Path(args.output)
    output_dir.mkdir(parents=True, exist_ok=True)

    print("正在创建导出任务...")
    result = api_request(f"{base_url}/api/v1/group/exports", token, method="POST")
    export_id = result.get("id")
    print(f"导出任务已创建: {export_id}")

    # 轮询等待完成
    for _ in range(60):
        status = api_request(f"{base_url}/api/v1/group/exports/{export_id}", token)
        if status.get("status") == "completed":
            print("导出完成!")
            break
        elif status.get("status") == "failed":
            print("导出失败!")
            sys.exit(1)
        print(f"状态: {status.get('status', 'unknown')}... 等待中")
        time.sleep(2)
    else:
        print("导出超时")
        sys.exit(1)

    # 下载
    timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    filename = f"homebox-backup-{timestamp}.zip"
    output_path = output_dir / filename

    print(f"正在下载到: {output_path}")
    download_file(f"{base_url}/api/v1/group/exports/{export_id}/download", token, str(output_path))

    # 同时保存为 latest.zip 方便同步
    latest_path = output_dir / "latest.zip"
    import shutil
    shutil.copy2(str(output_path), str(latest_path))
    print(f"已更新: {latest_path}")

    size_mb = output_path.stat().st_size / (1024 * 1024)
    print(f"备份完成! 大小: {size_mb:.1f} MB")


def cmd_import(args):
    """导入恢复"""
    base_url = args.url.rstrip("/")
    token = args.token
    input_path = Path(args.input)

    if not input_path.exists():
        print(f"错误: 文件不存在: {input_path}")
        sys.exit(1)

    print(f"正在上传备份文件: {input_path}")
    print("注意: 目标集合必须为空才能导入!")

    # multipart upload
    boundary = "----PythonSyncBoundary"
    filename = input_path.name
    file_data = input_path.read_bytes()

    body = (
        f"--{boundary}\r\n"
        f'Content-Disposition: form-data; name="file"; filename="{filename}"\r\n'
        f"Content-Type: application/zip\r\n\r\n"
    ).encode("utf-8") + file_data + f"\r\n--{boundary}--\r\n".encode("utf-8")

    headers = {
        "Authorization": f"Bearer {token}",
        "Content-Type": f"multipart/form-data; boundary={boundary}",
    }

    req = Request(f"{base_url}/api/v1/group/import", method="POST", headers=headers, data=body)
    try:
        with urlopen(req, timeout=300) as resp:
            result = json.loads(resp.read())
            print(f"导入任务已创建: {result.get('id')}")
            print("请在 HomeBox 界面中查看导入进度。")
    except HTTPError as e:
        print(f"导入失败 ({e.code}): {e.reason}")
        err_body = e.read().decode("utf-8", errors="replace")
        print(err_body[:500])
        sys.exit(1)


def cmd_list(args):
    """列出备份"""
    base_url = args.url.rstrip("/")
    token = args.token

    exports = api_request(f"{base_url}/api/v1/group/exports", token)
    items = exports.get("items", exports) if isinstance(exports, dict) else exports

    if not items:
        print("没有备份记录")
        return

    print(f"{'ID':<38} {'状态':<12} {'大小':<12} {'创建时间'}")
    print("-" * 80)
    for item in items:
        size = item.get("sizeBytes", 0)
        size_str = f"{size / (1024*1024):.1f} MB" if size > 0 else "-"
        created = item.get("createdAt", "")[:19]
        print(f"{item.get('id', ''):<38} {item.get('status', ''):<12} {size_str:<12} {created}")


def main():
    parser = argparse.ArgumentParser(description="HomeBox 数据库同步工具")
    subparsers = parser.add_subparsers(dest="command", help="操作命令")

    # export
    p_export = subparsers.add_parser("export", help="导出备份")
    p_export.add_argument("--url", default=os.environ.get("HOMEBOX_URL", "http://localhost:7745"))
    p_export.add_argument("--token", default=os.environ.get("HOMEBOX_TOKEN", ""))
    p_export.add_argument("--output", default=os.environ.get("HOMEBOX_SYNC_DIR", "./backups"))

    # import
    p_import = subparsers.add_parser("import", help="导入恢复")
    p_import.add_argument("--url", default=os.environ.get("HOMEBOX_URL", "http://localhost:7745"))
    p_import.add_argument("--token", default=os.environ.get("HOMEBOX_TOKEN", ""))
    p_import.add_argument("--input", required=True, help="备份ZIP文件路径")

    # list
    p_list = subparsers.add_parser("list", help="列出备份")
    p_list.add_argument("--url", default=os.environ.get("HOMEBOX_URL", "http://localhost:7745"))
    p_list.add_argument("--token", default=os.environ.get("HOMEBOX_TOKEN", ""))

    args = parser.parse_args()

    if not args.command:
        parser.print_help()
        sys.exit(1)

    if not args.token:
        print("错误: 请提供 API Token (--token 或 HOMEBOX_TOKEN 环境变量)")
        sys.exit(1)

    {"export": cmd_export, "import": cmd_import, "list": cmd_list}[args.command](args)


if __name__ == "__main__":
    main()
