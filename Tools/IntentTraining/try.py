#!/usr/bin/env python3
"""Быстрая проверка модели без Unity:  python3 try.py "ваше величество, я принёс сыр"
Без аргументов читает фразы со стандартного ввода (по одной в строке)."""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from train import Exported, LABELS

d = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "model.json"), encoding="utf-8"))
m = Exported(d["vocab"], d["idf"], [{int(j): w for j, w in x.items()} for x in d["W"]], d["b"])
lines = sys.argv[1:] or [l.rstrip("\n") for l in sys.stdin]
for t in lines:
    p = m.predict(t)
    top = sorted(zip(LABELS, p), key=lambda x: -x[1])[:4]
    print("%-50s %s" % (t, "  ".join("%s=%.2f" % (l, v) for l, v in top)))
