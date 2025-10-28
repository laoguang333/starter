#!/usr/bin/env python3
"""跨平台构建与调试脚本。

支持在 Windows 与 WSL/类 Unix 环境下统一调用 dotnet 构建、运行 CLI 测试。
"""

from __future__ import annotations

import argparse
import os
import platform
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
CLI_PROJECT = ROOT / "launcher-cli"
GUI_PROJECT = ROOT / "launcher"


def find_dotnet() -> str:
    """寻找 dotnet 可执行文件，兼容 Windows 与 WSL。"""
    candidates: list[Path] = []

    if sys.platform.startswith("linux") and "microsoft" in platform.release().lower():
        candidates.append(Path("/mnt/c/Program Files/dotnet/dotnet.exe"))

    if sys.platform.startswith("win"):
        candidates.extend([
            Path(os.environ.get("ProgramW6432", r"C:/Program Files")) / "dotnet/dotnet.exe",
            Path(os.environ.get("ProgramFiles", r"C:/Program Files")) / "dotnet/dotnet.exe",
        ])

    for candidate in candidates:
        if candidate.exists():
            return str(candidate)

    dotnet = shutil.which("dotnet")
    if dotnet:
        return dotnet

    raise SystemExit("未找到 dotnet，请确认 .NET SDK 已安装并在 PATH 中。")


def run_command(cmd: list[str], *, cwd: Path = ROOT, check: bool = True) -> int:
    """执行外部命令，打印命令行并返回退出码。"""
    print("$", " ".join(cmd))
    completed = subprocess.run(cmd, cwd=cwd, check=check)
    return completed.returncode


def path_for_dotnet(path: Path, dotnet_path: str) -> str:
    """将路径转换为 dotnet 可接受的格式（处理 WSL -> Windows）。"""
    resolved = path.resolve()
    if dotnet_path.lower().endswith(".exe") and sys.platform.startswith("linux"):
        parts = resolved.parts
        if len(parts) > 3 and parts[0] == "/" and parts[1] == "mnt":
            drive = parts[2].upper()
            rest = Path(*parts[3:])
            rest_str = str(rest).replace('/', r'\\')
            prefix = "\\" if rest_str else ""
            return f"{drive}:{prefix}{rest_str}"
    return str(resolved)


def handle_build(args: argparse.Namespace) -> int:
    dotnet = find_dotnet()
    cmd = [dotnet, "build"]
    if args.configuration:
        cmd.extend(["--configuration", args.configuration])
    if args.no_restore:
        cmd.append("--no-restore")
    return run_command(cmd)


def launcher_cli_base(dotnet: str, *, no_build: bool) -> list[str]:
    cmd = [dotnet, "run", "--project", path_for_dotnet(CLI_PROJECT, dotnet)]
    if no_build:
        cmd.append("--no-build")
    cmd.append("--")
    return cmd


def handle_cli_search(args: argparse.Namespace) -> int:
    dotnet = find_dotnet()
    cmd = launcher_cli_base(dotnet, no_build=args.no_build)
    if not args.query:
        raise SystemExit("请提供查询关键字")
    cmd.extend(["search", *args.query])
    return run_command(cmd)


def handle_cli_reindex(args: argparse.Namespace) -> int:
    dotnet = find_dotnet()
    cmd = launcher_cli_base(dotnet, no_build=args.no_build)
    cmd.append("reindex")
    if args.print is not None:
        cmd.extend(["--print", str(args.print)])
    return run_command(cmd)


def handle_cli_passthrough(args: argparse.Namespace) -> int:
    dotnet = find_dotnet()
    cmd = launcher_cli_base(dotnet, no_build=args.no_build)
    cmd.extend(args.raw)
    return run_command(cmd)


def create_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Launcher 项目辅助脚本")
    subparsers = parser.add_subparsers(dest="command")

    build_parser = subparsers.add_parser("build", help="执行 dotnet build")
    build_parser.add_argument("--configuration", "-c", help="Build 配置，例如 Debug/Release")
    build_parser.add_argument("--no-restore", action="store_true", help="跳过还原")
    build_parser.set_defaults(func=handle_build)

    cli_parser = subparsers.add_parser("cli", help="运行 launcher-cli 工具")
    cli_parser.add_argument("--no-build", action="store_true", help="跳过运行前的自动构建")
    cli_sub = cli_parser.add_subparsers(dest="cli_command")

    search_parser = cli_sub.add_parser("search", help="执行搜索命令")
    search_parser.add_argument("query", nargs=argparse.REMAINDER, help="查询关键字")
    search_parser.set_defaults(func=handle_cli_search)

    reindex_parser = cli_sub.add_parser("reindex", help="重新加载本地索引")
    reindex_parser.add_argument("--print", type=int, help="输出前 N 条索引条目")
    reindex_parser.set_defaults(func=handle_cli_reindex)

    passthrough_parser = cli_sub.add_parser("raw", help="自定义传递参数给 launcher-cli")
    passthrough_parser.add_argument("raw", nargs=argparse.REMAINDER, help="原样传递的参数")
    passthrough_parser.set_defaults(func=handle_cli_passthrough)

    return parser


def main(argv: list[str] | None = None) -> int:
    parser = create_parser()
    args = parser.parse_args(argv)
    if not hasattr(args, "func"):
        parser.print_help()
        return 1

    return args.func(args)


if __name__ == "__main__":
    raise SystemExit(main())
