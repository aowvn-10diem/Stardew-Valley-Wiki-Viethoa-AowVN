#!/bin/bash
# Dịch phần mạng cho Switch thành một tệp .o, gom sẵn các phần cần của mbedTLS để máy người dựng không phải cài thêm gói devkitPro nào.
#   DEVKITPRO=/opt/devkitpro tools/dung_ban/smapi_switch/mang/dung.sh <tệp ra>      (cần switch-dev và switch-mbedtls; image devkitpro/devkita64 có đủ)
set -e
RA=${1:?thiếu tệp ra}; D=${DEVKITPRO:-/opt/devkitpro}; B=$D/devkitA64/bin/aarch64-none-elf; M=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
$B-gcc -Wall -Wextra -Werror -O2 -march=armv8-a+crc+crypto -mtune=cortex-a57 -mtp=soft -fPIE -ffunction-sections -D__SWITCH__ -I"$D/portlibs/switch/include" -I"$D/libnx/include" -c "$M/aowvn_mang.c" -o "$T/m.o"
$B-ld -r -o "$RA" "$T/m.o" -L"$D/portlibs/switch/lib" --start-group -lmbedtls -lmbedx509 -lmbedcrypto --end-group
# giấu tên hàm mbedTLS bên trong, chỉ chừa hàm của mình
$B-objcopy --strip-debug --wildcard --localize-symbol='mbedtls_*' "$RA"
$B-nm -u "$RA" | awk '{print $2}' | tr '\n' ' '; echo; ls -l "$RA"
