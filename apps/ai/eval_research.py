#!/usr/bin/env python3
"""Avalia o Research Desk contra o golden dataset.

Uso: python3 eval_research.py [--api http://localhost:5000] [--only q01,q05] [--workers 3]

Para cada pergunta mede:
  - hit: todas as keywords 'must' aparecem na resposta (case-insensitive)
  - hallucination: nenhuma keyword 'forbid' aparece
  - verification: status esperado (se definido)
  - latência e provider usado

Saída: tabela por pergunta + resumo (accuracy, hallucination rate, latência média).
"""
import argparse, json, sys, time, unicodedata
import urllib.request
from concurrent.futures import ThreadPoolExecutor


def norm(s: str) -> str:
    s = unicodedata.normalize("NFKD", s)
    return "".join(c for c in s if not unicodedata.combining(c)).lower()


def ask(api: str, question: str, anon: str) -> dict:
    req = urllib.request.Request(
        f"{api}/api/research/ask",
        data=json.dumps({"question": question, "anonymousId": anon}).encode(),
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=180) as r:
        return json.load(r)


def score(item: dict, resp: dict) -> dict:
    answer = norm(resp.get("answer", ""))
    must = [norm(k) for k in item.get("must", [])]
    forbid = [norm(k) for k in item.get("forbid", [])]
    missing = [k for k in must if k not in answer]
    hit = len(missing) == 0
    hallucinated = [k for k in forbid if k in answer]
    ver = (resp.get("verification") or {}).get("status", "?")
    expect = item.get("expect")
    ver_ok = expect is None or ver == expect
    return {
        "id": item["id"], "hit": hit, "missing": missing,
        "hallucinated": hallucinated, "verification": ver,
        "ver_ok": ver_ok, "provider": resp.get("modelVersion", "?"),
        "latency_ok": True,
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--api", default="http://localhost:5000")
    ap.add_argument("--dataset", default="golden_research.json")
    ap.add_argument("--only", default="")
    ap.add_argument("--workers", type=int, default=3)
    args = ap.parse_args()

    data = json.load(open(args.dataset))
    questions = data["questions"]
    if args.only:
        keep = set(args.only.split(","))
        questions = [q for q in questions if q["id"] in keep]

    def run(item):
        t0 = time.time()
        try:
            resp = ask(args.api, item["question"], f"eval-{item['id']}")
            s = score(item, resp)
            s["seconds"] = round(time.time() - t0, 1)
            return s
        except Exception as e:
            return {"id": item["id"], "hit": False, "missing": ["<erro>"],
                    "hallucinated": [], "verification": "error",
                    "ver_ok": False, "provider": "?",
                    "seconds": round(time.time() - t0, 1), "error": str(e)[:80]}

    results = []
    with ThreadPoolExecutor(max_workers=args.workers) as ex:
        for s in ex.map(run, questions):
            results.append(s)
            flag = "OK " if s["hit"] and not s["hallucinated"] else "FALHA"
            extra = f" | alucinação:{s['hallucinated']}" if s["hallucinated"] else ""
            print(f"{flag} {s['id']:4} {s['seconds']:6.1f}s {s['provider'][:28]:28} ver={s['verification']:11} {s.get('error','')}{extra}", flush=True)

    n = len(results)
    hits = sum(1 for r in results if r["hit"] and not r["hallucinated"])
    halluc = sum(1 for r in results if r["hallucinated"])
    ver_scored = [r for r in results if r.get("ver_ok") is not None]
    ver_ok = sum(1 for r in ver_scored if r["ver_ok"])
    lat = sorted(r["seconds"] for r in results)
    print(f"\n=== RESUMO ({n} perguntas) ===")
    print(f"accuracy (hit+sem alucinação): {hits}/{n} = {hits/n:.0%}")
    print(f"alucinações (forbid hit):      {halluc}/{n}")
    print(f"verification esperada OK:      {ver_ok}/{len(ver_scored)}")
    print(f"latência: mediana {lat[n//2]:.1f}s | p90 {lat[int(n*0.9)]:.1f}s | max {lat[-1]:.1f}s")
    fails = [r for r in results if not r["hit"] or r["hallucinated"]]
    if fails:
        print("\nfalhas:")
        for r in fails:
            print(f"  {r['id']}: missing={r['missing']} forbid={r['hallucinated']} err={r.get('error','')}")


if __name__ == "__main__":
    main()
