#!/bin/sh
# LLVM (clang) gerekir. SDK gerekmez: ithal kutuphaneleri burada uretilir.
cd "$(dirname "$0")" || exit 1
L="/c/Program Files/LLVM/bin"; T=$(mktemp -d); W=$(cygpath -m "$T")
def() { printf 'LIBRARY %s.dll\nEXPORTS\n' "$1" > "$T/$1.def"; shift_=$1; shift; for f in "$@"; do echo "$f" >> "$T/$shift_.def"; done
  "$L/llvm-dlltool.exe" -m i386 -k -d "$W/$shift_.def" -l "$W/$shift_.lib"; }
def kernel32 GetTickCount@0 GetFileAttributesA@4 FlushInstructionCache@12 GetModuleFileNameW@12 GetModuleHandleA@4 GetModuleHandleExW@12 VirtualProtect@16 LoadLibraryW@4 GetProcAddress@8 GetSystemDirectoryW@8 Sleep@4 QueryPerformanceCounter@4 QueryPerformanceFrequency@4
def user32 SendMessageW@16 SetCursor@4 GetWindowLongW@8 SetWindowLongW@12 SetWindowPos@28 MonitorFromPoint@12 GetForegroundWindow@0 ClipCursor@4 GetMonitorInfoW@8 GetWindowRect@8 IsIconic@4 DisableProcessWindowsGhosting@0 ShowWindow@8 DefWindowProcW@16 CallWindowProcW@20 GetDC@4 ReleaseDC@8
def gdi32 GetDeviceCaps@8
def winmm timeBeginPeriod@4
printf 'LIBRARY d3d9.dll\nEXPORTS\nDirect3DCreate9=Kopru\nDirectDrawCreate=DDraw\n' > "$T/d.def"
"$L/clang.exe" --target=i686-pc-windows-msvc -O2 -ffreestanding -fshort-wchar -fno-builtin -mno-stack-arg-probe -c d3d9.c -o "$W/d.obj" &&
"$L/lld-link.exe" /dll /machine:x86 /nodefaultlib /entry:DllMain /def:"$W/d.def" /out:d3d9.dll /implib:"$W/d.lib" "$W/d.obj" "$W/kernel32.lib" "$W/user32.lib" "$W/gdi32.lib" "$W/winmm.lib"
