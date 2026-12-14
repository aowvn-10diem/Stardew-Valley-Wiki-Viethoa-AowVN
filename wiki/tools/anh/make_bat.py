#!/usr/bin/env python3
"""Sinh tai_anh.bat: 1 file chay duoc tren Windows (batch + PowerShell nhung ben trong, kem danh sach anh).
Dung: python3 make_bat.py <urls.txt> <ra.bat>"""
import sys, zlib, base64, textwrap, os
B = "https://stardewvalleywiki.com/mediawiki/images/"
paths = [l.strip()[len(B):] for l in open(sys.argv[1], encoding="utf-8") if l.strip()]
c = zlib.compressobj(9, zlib.DEFLATED, -15)
raw = c.compress("\n".join(paths).encode("utf-8")) + c.flush()
blob = "\n".join(textwrap.wrap(base64.b64encode(raw).decode(), 120))
head = (
    "@echo off\r\n"
    "chcp 65001 >nul\r\n"
    "title Tai anh wiki Stardew Valley Viet hoa\r\n"
    "powershell -NoProfile -ExecutionPolicy Bypass -Command \"$env:BATFILE='%~f0'; $env:BATDIR='%~dp0'; "
    "$s=[IO.File]::ReadAllText($env:BATFILE,[Text.Encoding]::UTF8); $i=$s.IndexOf('#PS1#'+'START'); $j=$s.LastIndexOf('#PS1#'+'DATA'); "
    "Invoke-Expression $s.Substring($i,$j-$i)\"\r\n"
    "echo.\r\n"
    "pause\r\n"
    "exit /b\r\n"
)
ps = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "tai_anh.ps1.tpl"), encoding="utf-8").read().replace("\r\n", "\n")
body = ps + "#PS1#" + "DATA\n" + blob + "\n"
open(sys.argv[2], "w", encoding="utf-8", newline="").write(head + body.replace("\n", "\r\n"))
print(len(paths), "anh ->", sys.argv[2], os.path.getsize(sys.argv[2]), "byte")
