"""
Pobiera z repozytorium statsbomb/open-data (GitHub) pliki potrzebne dla jednego sezonu:
  data/matches/{competition_id}/{season_id}.json
  data/events/{match_id}.json
  data/lineups/{match_id}.json

Pliki trafiają do data/raw/statsbomb/ (katalog jest w .gitignore)
Pliki już pobrane są pomijane, więc skrypt można przerwać i uruchomić ponownie.

Użycie:
  python etl/download_statsbomb.py                       # Premier League 2015/16
  python etl/download_statsbomb.py --competition 12 --season 27  # Serie A 2015/16

Źródło danych: StatsBomb Open Data (https://github.com/statsbomb/open-data).
"""
from __future__ import annotations

import argparse
import json
import sys
import threading
import time
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

import requests
from tqdm import tqdm

BASE_URL = "https://raw.githubusercontent.com/statsbomb/open-data/master/data"
ROOT = Path(__file__).resolve().parent.parent
DEFAULT_OUT = ROOT / "data" / "raw" / "statsbomb"

_local = threading.local()


def _session() -> requests.Session:
    #osobna sesja HTTP na wątek
    if not hasattr(_local, "session"):
        _local.session = requests.Session()
    return _local.session


def fetch(rel_path: str, out_dir: Path, force: bool = False) -> str:
    """Pobiera jeden plik. Zwraca 'ok', 'skip' albo 'missing'."""
    target = out_dir / rel_path
    if not force and target.exists() and target.stat().st_size > 0:
        return "skip"

    target.parent.mkdir(parents=True, exist_ok=True)
    url = f"{BASE_URL}/{rel_path}"
    for attempt in range(1, 4):
        try:
            r = _session().get(url, timeout=60)
            if r.status_code == 404:
                return "missing"
            r.raise_for_status()
            #zapis przez plik tymczasowy - przerwane pobieranie nie zostawi uszkodzonego pliku
            tmp = target.with_suffix(target.suffix + ".part")
            tmp.write_bytes(r.content)
            tmp.replace(target)
            return "ok"
        except requests.RequestException:
            if attempt == 3:
                raise
            time.sleep(2 * attempt)
    return "missing"


def main() -> int:
    ap = argparse.ArgumentParser(description="Pobieranie danych StatsBomb Open Data")
    ap.add_argument("--competition", type=int, default=2, help="competition_id (domyślnie 2 = Premier League)")
    ap.add_argument("--season", type=int, default=27, help="season_id (domyślnie 27 = 2015/2016)")
    ap.add_argument("--out", type=Path, default=DEFAULT_OUT, help="katalog docelowy")
    ap.add_argument("--workers", type=int, default=8, help="liczba równoległych pobrań")
    ap.add_argument("--force", action="store_true", help="pobierz ponownie także istniejące pliki")
    args = ap.parse_args()

    matches_rel = f"matches/{args.competition}/{args.season}.json"
    print(f"Pobieram listę meczów: {matches_rel}")
    status = fetch(matches_rel, args.out, force=True)
    if status == "missing":
        print("Nie ma takiego sezonu w StatsBomb Open Data. Sprawdź competition_id i season_id.")
        return 1

    matches = json.loads((args.out / matches_rel).read_text(encoding="utf-8"))
    match_ids = sorted(m["match_id"] for m in matches)
    comp = matches[0]["competition"]["competition_name"] if matches else "?"
    season = matches[0]["season"]["season_name"] if matches else "?"
    print(f"{comp} {season}: {len(match_ids)} meczów")

    files = [f"{kind}/{mid}.json" for mid in match_ids for kind in ("lineups", "events")]
    counts = {"ok": 0, "skip": 0, "missing": 0, "error": 0}
    errors: list[str] = []

    with ThreadPoolExecutor(max_workers=args.workers) as pool:
        futures = {pool.submit(fetch, rel, args.out, args.force): rel for rel in files}
        for fut in tqdm(as_completed(futures), total=len(futures), unit="plik"):
            rel = futures[fut]
            try:
                counts[fut.result()] += 1
            except Exception as exc:  #noqa: BLE001 – raportuje i lece dalej
                counts["error"] += 1
                errors.append(f"{rel}: {exc}")

    print(
        f"Gotowe. Pobrane: {counts['ok']}, już były: {counts['skip']}, "
        f"brak w repozytorium: {counts['missing']}, błędy: {counts['error']}"
    )
    for e in errors[:10]:
        print("  BŁĄD", e)
    if errors:
        print("Uruchom skrypt ponownie – pobierze tylko brakujące pliki.")
    print(f"Dane w: {args.out}")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
