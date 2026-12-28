# Dựng aowvn-viethoa.nro CHƯA có dữ liệu (cần devkitA64 + libnx). Dữ liệu việt hóa gắn sau bằng nro.py.
include $(DEVKITPRO)/libnx/switch_rules
ARCH := -march=armv8-a+crc+crypto -mtune=cortex-a57 -mtp=soft -fPIE
CFLAGS := -g -O2 -Wall -Wno-format-truncation -ffunction-sections $(ARCH) -D__SWITCH__ -I$(LIBNX)/include
NRO := build/aowvn-viethoa.nro
OBJ := build/main.o build/cai.o build/man.o build/nhat_ky.o
$(NRO): build/aowvn-viethoa.elf build/ten.nacp icon.jpg
	elf2nro $< $@ --icon=icon.jpg --nacp=build/ten.nacp
build/aowvn-viethoa.elf: $(OBJ)
	$(CC) -specs=$(LIBNX)/switch.specs -g $(ARCH) $^ -L$(LIBNX)/lib -lnx -o $@
build/ten.nacp:
	mkdir -p build; nacptool --create "Viet hoa Stardew Valley" "AowVN" "1.0" $@
build/%.o: source/%.c source/cai.h source/man.h source/nhat_ky.h
	mkdir -p build; $(CC) $(CFLAGS) -c $< -o $@
