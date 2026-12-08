#!/usr/bin/env python3
"""Обучение модели понимания фраз и экспорт её в C# (Assets/Scripts/AI/IntentWeights.cs).

Модель: «мешок символьных n-грамм» (2-4 символа внутри слова + целые слова) -> TF-IDF ->
по одной логистической регрессии на каждое намерение (multi-label, one-vs-rest).
Обучение занимает несколько секунд на обычном ноутбуке. Нужны numpy, scipy, scikit-learn.

    python3 make_dataset.py   # собрать train.csv
    python3 train.py          # обучить, проверить на test_handwritten.csv, записать IntentWeights.cs

Функции norm() и features() ниже зеркально повторены в C# (IntentModel.cs): менять их можно только вместе.
"""
import csv, math, os, sys, warnings
warnings.filterwarnings("ignore")
from collections import Counter
import numpy as np
from scipy import sparse
from sklearn.linear_model import LogisticRegression

HERE = os.path.dirname(os.path.abspath(__file__))
OUT_CS = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Scripts", "AI", "IntentWeights.cs"))
LABELS = ["greet", "soup", "sun_fear", "home", "respect", "cheese", "gift", "ball", "sorry",
          "human_slip", "sun_love"]
MAX_CHARS = 300      # длиннее обрезаем
MAX_WORD = 24        # слова длиннее обрезаем


def norm(s):
    s = s[:MAX_CHARS].lower().replace("ё", "е")
    out = []
    for ch in s:
        ok = ("a" <= ch <= "z") or ("0" <= ch <= "9") or ("а" <= ch <= "я")
        out.append(ch if ok else " ")
    return "".join(out).split()


def grams(text):
    """Все признаки сообщения: слово целиком ('#слово') и n-граммы 2..4 внутри слова с пробелами по краям."""
    res = []
    for w in norm(text):
        w = w[:MAX_WORD]
        res.append("#" + w)
        p = " " + w + " "
        for n in (2, 3, 4):
            for i in range(len(p) - n + 1):
                res.append(p[i:i + n])
    return res


def read_csv(path):
    rows = []
    with open(path, encoding="utf-8") as f:
        for r in csv.reader(f, delimiter=";"):
            if not r or r[0] == "text":
                continue
            labs = set(x for x in (r[1].split("+") if len(r) > 1 else []) if x)
            bad = labs - set(LABELS)
            assert not bad, (path, r, bad)
            rows.append((r[0], labs))
    return rows


def build_vocab(docs, min_df):
    df = Counter()
    for d in docs:
        df.update(set(grams(d)))
    return sorted(g for g, c in df.items() if c >= min_df)


def idf_for(docs, vocab):
    index = {g: i for i, g in enumerate(vocab)}
    df = np.zeros(len(vocab))
    for d in docs:
        for g in set(grams(d)):
            j = index.get(g)
            if j is not None:
                df[j] += 1
    n = len(docs)
    return np.log((1.0 + n) / (1.0 + df)) + 1.0, index


def matrix(docs, index, idf):
    rows, cols, vals = [], [], []
    for r, d in enumerate(docs):
        cnt = Counter(g for g in grams(d) if g in index)
        v = {index[g]: (1.0 + math.log(c)) * idf[index[g]] for g, c in cnt.items()}
        norm2 = math.sqrt(sum(x * x for x in v.values()))
        if norm2 > 0:
            for j, x in v.items():
                rows.append(r); cols.append(j); vals.append(x / norm2)
    return sparse.csr_matrix((vals, (rows, cols)), shape=(len(docs), len(index)))


def Y(rows):
    return np.array([[1 if l in labs else 0 for l in LABELS] for _, labs in rows])


class Exported:
    """Модель ровно в том виде, в каком она попадёт в C# (округлённые веса)."""
    def __init__(self, vocab, idf, W, b):
        self.vocab = vocab
        self.index = {g: i for i, g in enumerate(vocab)}
        self.idf = idf
        self.W = W      # список по намерениям: dict индекс -> вес
        self.b = b

    def predict(self, text):
        cnt = Counter(g for g in grams(text) if g in self.index)
        v = {self.index[g]: (1.0 + math.log(c)) * self.idf[self.index[g]] for g, c in cnt.items()}
        nrm = math.sqrt(sum(x * x for x in v.values()))
        out = []
        for k in range(len(LABELS)):
            z = self.b[k]
            if nrm > 0:
                z += sum(self.W[k].get(j, 0.0) * x / nrm for j, x in v.items())
            out.append(1.0 / (1.0 + math.exp(-z)))
        return out


def report(model, rows, th, title):
    tp = np.zeros(len(LABELS)); fp = np.zeros(len(LABELS)); fn = np.zeros(len(LABELS))
    wrong = []
    for text, labs in rows:
        p = model.predict(text)
        pred = {LABELS[k] for k in range(len(LABELS)) if p[k] >= th[LABELS[k]]}
        for k, l in enumerate(LABELS):
            if l in pred and l in labs: tp[k] += 1
            elif l in pred: fp[k] += 1
            elif l in labs: fn[k] += 1
        if pred != labs:
            wrong.append((text, sorted(labs), sorted(pred)))
    print("\n== %s (%d фраз, порог по намерениям)" % (title, len(rows)))
    print("%-11s %6s %6s %6s %6s" % ("намерение", "точн.", "полн.", "F1", "всего"))
    for k, l in enumerate(LABELS):
        pr = tp[k] / (tp[k] + fp[k]) if tp[k] + fp[k] else 1.0
        rc = tp[k] / (tp[k] + fn[k]) if tp[k] + fn[k] else 1.0
        f1 = 2 * pr * rc / (pr + rc) if pr + rc else 0.0
        print("%-11s %6.2f %6.2f %6.2f %6d" % (l, pr, rc, f1, tp[k] + fn[k]))
    exact = 1 - len(wrong) / len(rows)
    print("Фраз распознано полностью верно: %.1f%%" % (exact * 100))
    return wrong, exact


def main():
    train = read_csv(os.path.join(HERE, "train.csv"))
    test = read_csv(os.path.join(HERE, "test_handwritten.csv"))
    docs = [t for t, _ in train]
    Ytr = Y(train)
    print("обучающих фраз:", len(train), " рукописных тестовых:", len(test))

    # этап 1: L1-регуляризация выбирает полезные признаки
    vocab1 = build_vocab(docs, 3)
    idf1, index1 = idf_for(docs, vocab1)
    X1 = matrix(docs, index1, idf1)
    keep = set()
    for k in range(len(LABELS)):
        m = LogisticRegression(penalty="l1", solver="liblinear", C=1.2, max_iter=300)
        m.fit(X1, Ytr[:, k])
        keep.update(np.nonzero(m.coef_[0])[0].tolist())
    vocab = sorted(vocab1[i] for i in keep)
    print("признаков: %d -> выбрано %d" % (len(vocab1), len(vocab)))

    # этап 2: настоящее обучение на выбранных признаках
    idf, index = idf_for(docs, vocab)
    X = matrix(docs, index, idf)
    W, b = [], []
    for k in range(len(LABELS)):
        m = LogisticRegression(solver="liblinear", C=5.0, max_iter=500)
        m.fit(X, Ytr[:, k])
        w = {}
        for j, x in enumerate(m.coef_[0]):
            q = round(float(x), 2)
            if abs(q) >= 0.02:
                w[j] = q
        W.append(w)
        b.append(round(float(m.intercept_[0]), 2))
    idf_q = [round(float(x), 3) for x in idf]
    model = Exported(vocab, idf_q, W, b)

    th = {l: 0.6 for l in LABELS}
    # проверка на тех же данных (для сравнения) и на независимых рукописных фразах
    report(model, train[:3000], th, "обучающие данные (первые 3000)")
    wrong, exact = report(model, test, th, "РУКОПИСНЫЙ ТЕСТ (модель этих фраз не видела)")
    print("\nОшибки на рукописном тесте:")
    for t, want, got in wrong:
        print("  %-60s ожидали %s, получили %s" % (t, want or "-", got or "-"))
    fresh_path = os.path.join(HERE, "test_fresh.csv")
    if os.path.exists(fresh_path):
        fresh = read_csv(fresh_path)
        wrong_f, _ = report(model, fresh, th, "СВЕЖИЙ ТЕСТ (написан уже после первой настройки)")
        for t, want, got in wrong_f:
            print("  %-60s ожидали %s, получили %s" % (t, want or "-", got or "-"))
    print("\nПороги 0.4 / 0.6 / 0.8 на рукописном тесте:")
    for t_ in (0.4, 0.6, 0.8):
        _, e = report_quiet(model, test, t_)
        print("  порог %.1f: полностью верно %.1f%%" % (t_, e * 100))

    write_cs(model)
    write_parity(model, test)
    import json
    with open(os.path.join(HERE, "model.json"), "w", encoding="utf-8") as f:
        json.dump({"vocab": model.vocab, "idf": model.idf, "b": model.b,
                   "W": [{str(j): w for j, w in d.items()} for d in model.W]}, f, ensure_ascii=False)
    return 0


def report_quiet(model, rows, th):
    wrong = 0
    for text, labs in rows:
        p = model.predict(text)
        pred = {LABELS[k] for k in range(len(LABELS)) if p[k] >= th}
        if pred != labs:
            wrong += 1
    return wrong, 1 - wrong / len(rows)


def write_cs(m):
    def fmt(x):
        s = "%g" % x
        return s
    lines = []
    lines.append("// ФАЙЛ СОЗДАН АВТОМАТИЧЕСКИ скриптом Tools/IntentTraining/train.py. Руками не править.")
    lines.append("// Веса маленькой модели понимания фраз (TF-IDF по символьным n-граммам + логистическая регрессия).")
    lines.append("public static class IntentWeights")
    lines.append("{")
    lines.append('    public const string Labels = "%s";' % " ".join(LABELS))
    lines.append('    public const string Grams = "%s";' % "|".join(m.vocab))
    lines.append('    public const string Idf = "%s";' % " ".join(fmt(x) for x in m.idf))
    lines.append('    public const string Bias = "%s";' % " ".join(fmt(x) for x in m.b))
    lines.append("    // для каждого намерения: пары «номер признака:вес»")
    lines.append("    public static readonly string[] Weights =")
    lines.append("    {")
    for k in range(len(LABELS)):
        items = " ".join("%d:%s" % (j, fmt(w)) for j, w in sorted(m.W[k].items()))
        lines.append('        "%s",' % items)
    lines.append("    };")
    lines.append("}")
    assert '"' not in "|".join(m.vocab) and "\\" not in "|".join(m.vocab)
    with open(OUT_CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print("\nзаписано", OUT_CS, "(%d КБ)" % (os.path.getsize(OUT_CS) // 1024))


def write_parity(m, test):
    """Файл для проверки C#-реализации: фраза и ответы Python-версии."""
    path = os.path.join(HERE, "parity.tsv")
    extra = ["", "Грыз-грыз!", "СЫЫЫР ПАРМЕЗАН", "я человек", "ё Ё ёж", "ааааааааааааааааааааааааааааааааааааааааааа",
             "фраза с   лишними   пробелами и, знаками!!!", "123 abc", "ищу НОВЫЙ дом и боюсь солнца"]
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        for t in [t for t, _ in test] + extra:
            f.write(t + "\t" + " ".join("%.5f" % p for p in m.predict(t)) + "\n")
    print("записано", path)


if __name__ == "__main__":
    sys.exit(main())
