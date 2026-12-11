import json
import tkinter as tk
from pathlib import Path
from tkinter import messagebox, ttk

from character_stats import GROUPS, unit
from save_stats import HeroSave, commit, previous_backup, undo

HERE = Path(__file__).resolve().parent
SAVES = HERE.parent / "LongYinLiZhiZhuan_Data" / "Save"
BACKUPS = HERE / "Backups"


def slot_label(path):
    try:
        info = json.loads((path / "Info").read_bytes())
        name = info["SaveDetail"].splitlines()[0]
        return f"{path.name}    ·    {name}    ·    {info['SaveTime']}"
    except (OSError, ValueError, IndexError, KeyError, TypeError):
        return path.name


class Editor:
    def __init__(self, root):
        self.root = root
        self.save = None
        root.title("Long Yin Li Zhi Zhuan · Stat Editor")
        pane = ttk.Frame(root, padding=(24, 18))
        pane.pack(fill="both", expand=True)
        pane.columnconfigure(0, weight=1)
        ttk.Label(pane, text="Stat karakter", font=("Helvetica", 24, "bold")).grid(
            row=0, column=0, sticky="w")
        ttk.Label(pane, text="Tutup game sebelum menyimpan perubahan.").grid(
            row=1, column=0, sticky="w", pady=(1, 15))
        bar = ttk.Frame(pane)
        bar.grid(row=2, column=0, sticky="ew")
        bar.columnconfigure(0, weight=1)
        self.slots = sorted((p.parent for p in SAVES.glob("SaveSlot*/Hero")
                             if p.parent.name[8:].isdigit()), key=lambda p: int(p.name[8:]))
        self.selector = ttk.Combobox(bar, state="readonly", width=52,
                                     values=[slot_label(p) for p in self.slots])
        self.selector.grid(row=0, column=0, sticky="ew")
        self.selector.bind("<<ComboboxSelected>>", lambda _: self.load())
        ttk.Button(bar, text="Muat ulang", command=self.load).grid(row=0, column=1, padx=(8, 0))
        self.heading = ttk.Label(pane)
        self.heading.grid(row=3, column=0, sticky="w", pady=(10, 14))
        self.tabs = ttk.Notebook(pane)
        self.tabs.grid(row=4, column=0, sticky="ew")
        self.entries = {}
        self.current = {}
        for title, stats in GROUPS.items():
            table = ttk.Frame(self.tabs, padding=(12, 8))
            self.tabs.add(table, text=title)
            table.columnconfigure(0, weight=1)
            for col, label in enumerate(("Stat", "Di save", "Target baru", "Satuan")):
                ttk.Label(table, text=label, font=("Helvetica", 12, "bold")).grid(
                    row=0, column=col, sticky="w", padx=(0, 12), pady=(0, 5))
            for row, (key, name) in enumerate(stats.items(), 1):
                ttk.Label(table, text=name).grid(row=row, column=0, sticky="w", pady=2)
                self.current[key] = ttk.Label(table, text="—")
                self.current[key].grid(row=row, column=1, sticky="e", padx=(0, 16))
                self.entries[key] = ttk.Entry(table, width=13, justify="right")
                self.entries[key].grid(row=row, column=2, pady=2)
                ttk.Label(table, text=unit(key)).grid(row=row, column=3, sticky="w", padx=8)
            if title == "Vital & pemulihan":
                tip = ("Isi bonus dasar atau kapasitas akhir untuk HP dan MP. "
                       "Max menunjukkan kapasitas sebelum cedera.")
            elif title == "Pertahanan & gerak":
                tip = "Damage Resistance dan Injury Resistance memiliki batas 85% di panel game."
            else:
                tip = "Kosongkan target untuk mempertahankan nilainya."
            ttk.Label(table, text=tip, wraplength=470).grid(
                row=len(stats)+1, column=0, columnspan=4, sticky="w", pady=(8, 0))
        ttk.Label(pane, text="Simpan perubahan menerapkan target dari semua tab.").grid(
            row=5, column=0, sticky="w", pady=(10, 12))
        ttk.Separator(pane).grid(row=6, column=0, sticky="ew")
        self.feedback = ttk.Label(pane, wraplength=540)
        self.feedback.grid(row=7, column=0, sticky="w", pady=8)
        buttons = ttk.Frame(pane)
        buttons.grid(row=8, column=0, sticky="e")
        self.undo_button = ttk.Button(buttons, text="Urungkan edit terakhir", command=self.restore)
        self.undo_button.pack(side="left", padx=6)
        self.apply_button = ttk.Button(buttons, text="Simpan perubahan", command=self.apply)
        self.apply_button.pack(side="left")
        if self.slots:
            self.selector.current(0)
        self.load()

    def load(self, message=""):
        self.save = None
        self.apply_button.state(["disabled"])
        self.undo_button.state(["disabled"])
        for key, entry in self.entries.items():
            entry.delete(0, tk.END)
            self.current[key].configure(text="—")
        self.heading.configure(text="")
        if self.selector.current() < 0:
            self.feedback.configure(text="Belum ada slot berisi file Hero di folder save game.")
            return
        path = self.slots[self.selector.current()]
        try:
            save = HeroSave(path / "Hero")
            self.save = save
            for key, label in self.current.items():
                # Round only the readout. Untouched values keep their full precision.
                value = save.stats.shown(key)
                label.configure(text=f"{float(value):.3f}".rstrip("0").rstrip("."))
            attrs = ("STR", "AGI", "INT", "WILL", "CON", "Meridian")
            detail = "   ".join(f"{name} {val:g}" for name, val in zip(attrs, save.attributes))
            self.heading.configure(text=f"{save.name}    ·    {detail}")
            self.apply_button.state(["!disabled"])
            if previous_backup(save, BACKUPS):
                self.undo_button.state(["!disabled"])
            self.feedback.configure(text=message or "Editor membuat backup otomatis saat menyimpan.")
        except (OSError, ValueError, TypeError, KeyError, IndexError) as exc:
            self.save = None
            self.feedback.configure(text=f"Gagal membaca {path.name}. {exc}")

    def apply(self):
        targets = {key: entry.get().strip() for key, entry in self.entries.items()
                   if entry.get().strip()}
        try:
            if commit(self.save, targets, BACKUPS):
                self.load("Tersimpan. Buka game dan load slot ini untuk memakai stat baru.")
            else:
                self.feedback.configure(text="Belum ada nilai yang berubah.")
        except (OSError, ValueError) as exc:
            messagebox.showerror("Gagal menyimpan", str(exc), parent=self.root)

    def restore(self):
        if not messagebox.askyesno("Urungkan edit",
                                   f"Kembalikan {self.save.path.parent.name} ke kondisi sebelum edit terakhir?",
                                   parent=self.root):
            return
        try:
            undo(self.save, BACKUPS)
            self.load("Edit diurungkan. Isi Hero sudah kembali persis seperti sebelum edit.")
        except (OSError, ValueError, EOFError) as exc:
            messagebox.showerror("Gagal memulihkan", str(exc), parent=self.root)


if __name__ == "__main__":
    window = tk.Tk()
    Editor(window)
    window.mainloop()
