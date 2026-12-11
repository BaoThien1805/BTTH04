"""Reproducible educational ML and quality checks; Python standard library only.

Synthetic history is explicitly labelled. Its holdout score is not evidence of
production release-risk accuracy or human productivity improvement.
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import math
import random
import re
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "artifacts" / "advanced"
FEATURES = ("files_changed", "lines_changed", "schema_changed", "ui_changed", "prior_failure_rate")
SCALES = (40.0, 1800.0, 1.0, 1.0, 1.0)


def save(name: str, value: object) -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    (OUTPUT / name).write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding="utf-8")


def sigmoid(value: float) -> float:
    return 1.0 / (1.0 + math.exp(-max(-40.0, min(40.0, value))))


def vector(row: dict) -> list[float]:
    values = [float(row[k]) for k in FEATURES]
    if any(not math.isfinite(x) or x < 0 for x in values):
        raise ValueError("Risk features must be finite and nonnegative.")
    if any(row[k] not in (0, 1) for k in ("schema_changed", "ui_changed")):
        raise ValueError("Change indicators must be binary.")
    if values[-1] > 1:
        raise ValueError("Prior failure rate must be within [0, 1].")
    return [1.0] + [x / scale for x, scale in zip(values, SCALES)]


def dot(left: list[float], right: list[float]) -> float:
    return sum(x * y for x, y in zip(left, right))


def risk_demo() -> dict:
    rng = random.Random(20261211)
    rows = []
    for sequence in range(360):
        row = dict(zip(FEATURES, [rng.randint(1, 40), rng.randint(10, 1800),
                                rng.randint(0, 1), rng.randint(0, 1), rng.uniform(0, .5)]))
        x = vector(row)
        # Synthetic labels sampled from a fixed latent process, with random noise.
        probability = sigmoid(dot([-3.4, 1.2, 1.7, 1.8, .9, 2.5], x))
        row.update(sequence=sequence, failed=int(rng.random() < probability), source="synthetic")
        rows.append(row)
    train, holdout = rows[:270], rows[270:]
    weights = [0.0] * (len(FEATURES) + 1)
    for _ in range(1600):
        gradient = [0.0] * len(weights)
        for row in train:
            x = vector(row)
            residual = sigmoid(dot(weights, x)) - row["failed"]
            for i, value in enumerate(x):
                gradient[i] += residual * value
        weights = [w - .12 * (g / len(train) + (.01 * w if i else 0))
                   for i, (w, g) in enumerate(zip(weights, gradient))]
    prediction = [int(sigmoid(dot(weights, vector(r))) >= .5) for r in holdout]
    actual = [r["failed"] for r in holdout]
    tp = sum(p == y == 1 for p, y in zip(prediction, actual))
    tn = sum(p == y == 0 for p, y in zip(prediction, actual))
    fp = sum(p == 1 and y == 0 for p, y in zip(prediction, actual))
    fn = sum(p == 0 and y == 1 for p, y in zip(prediction, actual))
    baseline = max(sum(actual), len(actual) - sum(actual)) / len(actual)
    model = {"algorithm": "logistic regression, L2 regularization", "features": FEATURES,
             "scales": SCALES, "weights": weights, "trainedOn": "synthetic history only",
             "split": "chronological 270 training / 90 holdout; no holdout fitting"}
    save("risk-model.json", model)
    examples = []
    for title, row in [
        ("small change", dict(zip(FEATURES, [2, 35, 0, 0, .02]))),
        ("schema and UI change", dict(zip(FEATURES, [34, 1550, 1, 1, .45]))),
    ]:
        score = sigmoid(dot(weights, vector(row)))
        examples.append({"scenario": title, "features": row, "score": round(score, 4),
                         "recommendation": "full regression and schema review" if score >= .5 else "standard checks"})
    report = {"executedAt": datetime.now(timezone.utc).isoformat(), "source": "synthetic",
              "trainRows": len(train), "holdoutRows": len(holdout), "seed": 20261211,
              "accuracy": (tp + tn) / len(actual), "majorityBaseline": baseline,
              "precision": tp / max(1, tp + fp), "recall": tp / max(1, tp + fn),
              "confusionMatrix": {"tp": tp, "tn": tn, "fp": fp, "fn": fn},
              "examples": examples,
              "policy": "Advisory only. Synthetic model never bypasses mandatory checks or authorizes deployment.",
              "limitations": "No real historical CI data; score is not calibrated for production; not human productivity."}
    OUTPUT.mkdir(parents=True, exist_ok=True)
    with (OUTPUT / "synthetic-ci-history.csv").open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    save("risk-evaluation.json", report)
    return report


def debt_scan() -> dict:
    findings = []
    for path in sorted((ROOT / "src").rglob("*.cs")):
        if "obj" in path.parts or "bin" in path.parts:
            continue
        text = path.read_text(encoding="utf-8-sig")
        lines = text.splitlines()
        branches = len(re.findall(r"\b(?:if|for|foreach|while|case|catch)\b|&&|\|\|", text))
        # File-level heuristics, intentionally not presented as exact cyclomatic complexity.
        findings.append({"file": path.relative_to(ROOT).as_posix(), "lines": len(lines),
                         "branchTokensEstimate": branches,
                         "reviewSuggested": len(lines) > 250 or branches > 35,
                         "emptyCatch": bool(re.search(r"catch(?:\s*\([^)]*\))?\s*\{\s*\}", text))})
    report = {"method": "heuristic lexical file scan, not compiler AST or exact cyclomatic complexity",
              "files": findings, "reviewCount": sum(r["reviewSuggested"] for r in findings),
              "emptyCatchCount": sum(r["emptyCatch"] for r in findings),
              "blockingPolicy": "Empty catch blocks are forbidden. Large files are review warnings."}
    save("technical-debt.json", report)
    if report["emptyCatchCount"]:
        raise RuntimeError("Empty catch detected.")
    return report


def rca_demo() -> dict:
    incidents = [
        {"id": "RCA01", "observed": "UPDATE of a missing original ID", "expected": "explicit failure without INSERT",
         "signals": ["SQL UPDATE missing row does not insert", "BLL preserves original update ID"],
         "diagnosis": "Keep originalId separately and never fallback to INSERT inside Update.",
         "fix": "BOHocSinh.UpdateAsync and DAOHocSinh.UpdateAsync", "kind": "regression"},
        {"id": "RCA02", "observed": "DataGridView formatted value has a wrong type", "expected": "text Nam/Nữ from boolean DTO",
         "signals": ["SQL find persists Unicode"],
         "diagnosis": "Bind a text column and format bool for display; preserve bool in DTO.",
         "fix": "MainForm.ConfigureGrid / CellFormatting", "kind": "code-review"},
        {"id": "RCA03", "observed": "MSB3021/MSB3026 locked GUI DLL during rebuild", "expected": "build can replace output",
         "signals": ["MSB3021", "QLHocSinh.GUI"],
         "diagnosis": "A previous GUI process still owns output DLLs; close the old instance and rebuild.",
         "fix": "Close old GUI, then rebuild; CI uses a clean workspace.", "kind": "observed build failure"},
    ]
    checks = json.loads((ROOT / "verification-results.json").read_text(encoding="utf-8-sig"))
    names = {r["name"]: r["passed"] for r in checks["results"]}
    for incident in incidents:
        incident["matchedChecks"] = {name: names[name] for name in incident["signals"] if name in names}
    report = {"method": "Codex-assisted diagnosis captured as reviewed incident records; deterministic evidence matching",
              "liveLlmService": False, "incidents": incidents,
              "limitation": "This command reproduces evidence mapping; it does not impersonate a live generative log-analysis service."}
    save("rca.json", report)
    return report


def self_test() -> dict:
    tests = []
    for name, bad in [
        ("negative feature", dict(zip(FEATURES, [-1, 5, 0, 0, .1]))),
        ("non-finite feature", dict(zip(FEATURES, [1, math.nan, 0, 0, .1]))),
        ("invalid rate", dict(zip(FEATURES, [1, 5, 0, 0, 1.1]))),
        ("non-binary indicator", dict(zip(FEATURES, [1, 5, 2, 0, .1]))),
    ]:
        try:
            vector(bad)
        except ValueError:
            tests.append({"name": name, "passed": True})
        else:
            raise AssertionError(f"Expected rejection: {name}")
    low = sigmoid(-10000)
    high = sigmoid(10000)
    assert 0 <= low < .001 and .999 < high <= 1
    tests.append({"name": "stable sigmoid at extreme inputs", "passed": True})
    risk = risk_demo()
    assert risk["examples"][0]["score"] < risk["examples"][1]["score"]
    tests.append({"name": "high-risk fixture scores above low-risk fixture", "passed": True})
    repeat = risk_demo()
    assert risk["confusionMatrix"] == repeat["confusionMatrix"]
    tests.append({"name": "seeded training is reproducible", "passed": True})
    report = {"total": len(tests), "failed": 0, "results": tests}
    save("ai-tool-checks.json", report)
    return report


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("operation", choices=["risk", "debt", "rca", "check", "all"])
    args = parser.parse_args()
    actions = {"risk": risk_demo, "debt": debt_scan, "rca": rca_demo, "check": self_test}
    for name in actions if args.operation == "all" else [args.operation]:
        result = actions[name]()
        print(json.dumps({"level": "INFO", "operation": name, "completed": True,
                          "summary": {k: v for k, v in result.items() if k in ("total", "failed", "accuracy", "reviewCount")}}))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
