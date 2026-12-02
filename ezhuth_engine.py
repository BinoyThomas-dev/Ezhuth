#!/usr/bin/env python3
"""
Ezhuth (എഴുത്ത്) — Cross-platform Open-Source Malayalam Layout Engine & Converter (MIT License)
Exact behavioral mirror of src/EzhuthEngine.cs and 4CLipika INI state machine:
- Parses BASE.INI and all MalayalamUnicode*.ini / Malayalam*.ini files (UTF-16LE & UTF-8)
- 10-slot rolling key-history buffer with longest-suffix matching
- Conjunct prefix dead-key token '900' (F1/F4), compound marker '500', backspace '8', reset '27'
- Table-driven ASCII <-> Unicode converter using convertor/*.txt
"""

from __future__ import annotations
import os
import sys
from dataclasses import dataclass
from typing import Dict, List, Tuple


@dataclass
class RuleResult:
    matched: bool = False
    backspaces: int = 0
    output_text: str = ""
    append_500: bool = False


def read_ini_text_auto(path: str) -> str:
    raw = open(path, "rb").read()
    if raw.startswith(b"\xff\xfe"):
        return raw[2:].decode("utf-16-le", errors="replace")
    if raw.startswith(b"\xfe\xff"):
        return raw[2:].decode("utf-16-be", errors="replace")
    if raw.startswith(b"\xef\xbb\xbf"):
        return raw[3:].decode("utf-8", errors="replace")
    return raw.decode("utf-8", errors="replace")


class KeyboardLayoutEngine:
    MAX_HISTORY = 10

    def __init__(self) -> None:
        self.rules: Dict[str, List[int]] = {}
        self.history: List[str] = []
        self.layout_name: str = "English"

    def load_ini(self, path: str, layout_name: str = "") -> int:
        self.rules.clear()
        self.reset()
        self.layout_name = layout_name or os.path.basename(path)
        text = read_ini_text_auto(path)
        in_consonent = False

        for raw in text.splitlines():
            line = raw.strip().strip("\ufeff\u200b")
            if not line or line.startswith("'") or line.startswith(";"):
                continue
            if line.startswith("[") and line.endswith("]"):
                sec = line[1:-1].strip().lower()
                in_consonent = (sec == "consonent")
                continue
            if not in_consonent:
                continue
            if "=" not in line:
                continue
            _, rest = line.split("=", 1)
            rest = rest.strip()
            if rest.lower() == "exit":
                break
            if "=" not in rest:
                continue
            key_seq, rhs = rest.split("=", 1)
            key_seq = key_seq.strip()
            rhs = rhs.strip()
            codes: List[int] = []
            valid = True
            for part in rhs.split(","):
                part = part.strip()
                if not part:
                    continue
                try:
                    codes.append(int(part))
                except ValueError:
                    valid = False
                    break
            if valid and codes:
                self.rules[key_seq] = codes
        return len(self.rules)

    def reset(self) -> None:
        self.history.clear()

    def _push(self, token: str) -> None:
        self.history.append(token)
        if len(self.history) > self.MAX_HISTORY:
            self.history = self.history[-self.MAX_HISTORY:]

    def push_conjunct_dead_key(self) -> None:
        """Push conjunct dead-key token 900 (F1 or F4 in 4C/Ezhuth Script)."""
        self._push("900")

    def process_ascii(self, ascii_code: int) -> RuleResult:
        if ascii_code == 27:
            self.reset()
            return RuleResult()
        if ascii_code == 8:
            if self.history:
                self.history.pop()
            return RuleResult()

        self._push(str(ascii_code))

        matched_codes = None
        for start in range(len(self.history)):
            candidate = "".join(self.history[start:])
            if candidate in self.rules:
                matched_codes = self.rules[candidate]
                break

        if matched_codes is None:
            return RuleResult()

        res = RuleResult(matched=True)
        chars: List[str] = []
        for code in matched_codes:
            if code == 8:
                res.backspaces += 1
            elif code == 500:
                res.append_500 = True
            elif 0 < code <= 0xFFFF:
                chars.append(chr(code))
        res.output_text = "".join(chars)
        if res.append_500:
            self._push("500")
        return res

    def type_sequence(self, events: List[str]) -> str:
        """Simulate typing a sequence of ASCII chars or special tokens ('F1', 'F4', 'ESC', 'BS')."""
        buf: List[str] = []
        for ev in events:
            if ev in ("F1", "F4", "900"):
                self.push_conjunct_dead_key()
            elif ev == "ESC":
                self.reset()
            elif ev == "BS":
                self.process_ascii(8)
                if buf:
                    buf.pop()
            else:
                for ch in ev:
                    res = self.process_ascii(ord(ch))
                    if res.matched:
                        if res.backspaces:
                            del buf[-res.backspaces:]
                        buf.extend(list(res.output_text))
                    else:
                        buf.append(ch)
        return "".join(buf)


class TextConvertor:
    def __init__(self) -> None:
        self.mappings: List[Tuple[str, str]] = []

    @staticmethod
    def _parse_seq(spec: str) -> str:
        out: List[str] = []
        for raw in spec.split(","):
            tok = raw.strip()
            if not tok:
                continue
            try:
                code = int(tok[2:], 16) if tok.upper().startswith("&H") else int(tok)
                if 0 < code <= 0xFFFF:
                    out.append(chr(code))
            except ValueError:
                pass
        return "".join(out)

    def load_table(self, path: str) -> int:
        self.mappings.clear()
        text = open(path, "r", encoding="utf-8", errors="replace").read()
        for raw in text.splitlines():
            line = raw.strip()
            if not line or line.startswith("'") or line.startswith(";") or "=" not in line:
                continue
            lhs, rhs = line.split("=", 1)
            src = self._parse_seq(lhs)
            dst = self._parse_seq(rhs)
            if src and dst:
                self.mappings.append((src, dst))
        self.mappings.sort(key=lambda pair: len(pair[0]), reverse=True)
        return len(self.mappings)

    def convert(self, text: str) -> str:
        if not text or not self.mappings:
            return text
        out: List[str] = []
        i = 0
        n = len(text)
        while i < n:
            matched = False
            for src, dst in self.mappings:
                if text.startswith(src, i):
                    out.append(dst)
                    i += len(src)
                    matched = True
                    break
            if not matched:
                out.append(text[i])
                i += 1
        return "".join(out)


if __name__ == "__main__":
    if len(sys.argv) >= 3 and sys.argv[1] == "--test-type":
        eng = KeyboardLayoutEngine()
        eng.load_ini(sys.argv[2])
        print(eng.type_sequence(sys.argv[3:]))
    else:
        print("Ezhuth Python Engine ready. Usage: python3 ezhuth_engine.py --test-type <ini_file> <tokens...>")
