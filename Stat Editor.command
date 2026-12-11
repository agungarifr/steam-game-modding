#!/bin/zsh
set -u
cd -- "${0:A:h}" || exit 1
for runner in /Library/Frameworks/Python.framework/Versions/Current/bin/python3 /Library/Frameworks/Python.framework/Versions/3.14/bin/python3 python3; do
    if "$runner" -c 'import tkinter' >/dev/null 2>&1; then
        exec "$runner" -B StatEditor/editor.py
    fi
done
echo "Editor memerlukan Python 3 dengan Tkinter untuk macOS."
read -r "?Tekan Return untuk menutup."
exit 1
