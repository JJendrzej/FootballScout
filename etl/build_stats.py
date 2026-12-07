"""
Buduje statystyki zawodnik × sezon z pobranych plików StatsBomb Open Data
i zapisuje je do PostgreSQL (tabele teams, players, player_season_stats)

Kroki:
  1. Lista meczów z matches/{competition}/{season}.json.
  2. Dla każdego meczu (osobno, żeby nie trzymać całego sezonu w pamięci):
     - lineups -> minuty gry każdego zawodnika i pozycje (z czasem gry na każdej),
     - events  -> zliczenia zdarzeń (strzały, xG, podania, odbiory...).
  3. Agregacja do sezonu: sumy + minuty. Wartości /90 i percentyle liczy API
  4. Zapis CSV (data/processed/) i upsert do bazy po (source, external_id)

Użycie:
  python etl/build_stats.py                    #Premier League 2015/16 -> baza z Dockera
  python etl/build_stats.py --no-db            #tylko CSV, bez bazy

Połączenie z bazą: zmienna środowiskowa DATABASE_URL albo --db
(domyślnie postgresql://scout:scout@localhost:5433/scoutapp – PostgreSQL z docker-compose)
"""
from __future__ import annotations

import argparse
import json
import math
import os
import sys
from collections import Counter, defaultdict
from dataclasses import dataclass, field
from datetime import datetime, timezone
from pathlib import Path

import pandas as pd
from countries_pl import COUNTRIES_PL, to_polish
from countries_pl import COUNTRIES_PL, normalize, to_polish

ROOT = Path(__file__).resolve().parent.parent
DEFAULT_RAW = ROOT / "data" / "raw" / "statsbomb"
DEFAULT_PROCESSED = ROOT / "data" / "processed"
DEFAULT_DB = "postgresql://scout:scout@localhost:5433/scoutapp"

#Pozycje StatsBomb -> grupy pozycji w aplikacji (enum Position w API).
POSITION_GROUPS: dict[str, str] = {
    "Goalkeeper": "Goalkeeper",
    "Right Back": "FullBack",
    "Left Back": "FullBack",
    "Right Wing Back": "FullBack",
    "Left Wing Back": "FullBack",
    "Center Back": "CentreBack",
    "Right Center Back": "CentreBack",
    "Left Center Back": "CentreBack",
    "Center Defensive Midfield": "DefensiveMidfielder",
    "Right Defensive Midfield": "DefensiveMidfielder",
    "Left Defensive Midfield": "DefensiveMidfielder",
    "Center Midfield": "CentralMidfielder",
    "Right Center Midfield": "CentralMidfielder",
    "Left Center Midfield": "CentralMidfielder",
    "Center Attacking Midfield": "AttackingMidfielder",
    "Right Attacking Midfield": "AttackingMidfielder",
    "Left Attacking Midfield": "AttackingMidfielder",
    "Right Midfield": "Winger",
    "Left Midfield": "Winger",
    "Right Wing": "Winger",
    "Left Wing": "Winger",
    "Center Forward": "Forward",
    "Right Center Forward": "Forward",
    "Left Center Forward": "Forward",
    "Secondary Striker": "Forward",
}

STAT_FIELDS = [
    "goals", "assists", "xg", "shots", "key_passes",
    "passes_attempted", "passes_completed", "progressive_passes",
    "tackles", "interceptions", "successful_dribbles", "pressures",
    # bramkarskie
    "shots_on_target_faced", "saves", "goals_conceded", "xg_on_target_faced",
    "full_matches", "clean_sheets", "claims", "sweeper_actions",
]
FLOAT_FIELDS = {"xg", "xg_on_target_faced"}

ON_TARGET = {"Goal", "Saved", "Saved To Post"}  #strzały celne w nomenklaturze StatsBomb

PITCH_GOAL = (120.0, 40.0)  #środek bramki rywala (boisko 120 × 80)
SHOOTOUT_PERIOD = 5         #rzuty karne po dogrywce – nie wliczam


#Pomocnicze
#---------------------------------------------------------------------------

def parse_clock(value: str) -> int:
    """'67:30' -> 4050 sekund (zegar meczowy StatsBomb, ciągły przez całe spotkanie)"""
    minutes, seconds = value.split(":")
    return int(minutes) * 60 + int(seconds)


def match_end_seconds(events: list[dict]) -> int:
    """Koniec meczu = najpóźniejsze zdarzenie poza serią rzutów karnych."""
    times = [e["minute"] * 60 + e["second"] for e in events if e.get("period", 1) < SHOOTOUT_PERIOD]
    return max(times, default=90 * 60)


def is_progressive(start: list[float] | None, end: list[float] | None) -> bool:
    """
    Podanie progresywne (pryjęta definicja):
    Podanie zbliża piłkę do środka bramki rywala o co najmniej 25%
    i nie zaczyna się w defensywnych 40% boiska (x < 48)
    """
    if not start or not end:
        return False
    if start[0] < 48:
        return False
    d0 = math.dist(start[:2], PITCH_GOAL)
    d1 = math.dist(end[:2], PITCH_GOAL)
    return d0 > 0 and d1 <= 0.75 * d0


def split_name(display: str) -> tuple[str, str]:
    """'Kevin De Bruyne' -> ('Kevin', 'De Bruyne'); 'Naldo' -> ('', 'Naldo')"""
    parts = display.split()
    if len(parts) <= 1:
        return "", display.strip()
    return parts[0], " ".join(parts[1:])


#Przetwarzanie jednego meczu
#---------------------------------------------------------------------------

def minutes_from_lineups(lineups: list[dict], end_s: int) -> dict[int, dict]:
    """Czas gry (sekundy) i pozycje każdego zawodnika w meczu"""
    result: dict[int, dict] = {}
    for team in lineups:
        for p in team.get("lineup", []):
            seconds = 0
            by_position: Counter[str] = Counter()
            for pos in p.get("positions", []):
                if (pos.get("from_period") or 1) >= SHOOTOUT_PERIOD:
                    continue
                start = parse_clock(pos["from"])
                stop = parse_clock(pos["to"]) if pos.get("to") else end_s
                dur = max(0, stop - start)
                seconds += dur
                by_position[pos["position"]] += dur
            result[p["player_id"]] = {
                "team_id": team["team_id"],
                "team_name": team["team_name"],
                "seconds": seconds,
                "positions": by_position,
                "info": p,
            }
    return result


def stats_from_events(events: list[dict]) -> dict[int, Counter]:
    """Zliczenia zdarzeń per zawodnik w jednym meczu."""
    stats: dict[int, Counter] = defaultdict(Counter)
    for e in events:
        if e.get("period") == SHOOTOUT_PERIOD:
            continue
        player = e.get("player")
        if not player:
            continue
        s = stats[player["id"]]
        etype = e["type"]["name"]

        if etype == "Shot":
            shot = e.get("shot", {})
            s["shots"] += 1
            s["xg"] += shot.get("statsbomb_xg") or 0.0
            if (shot.get("outcome") or {}).get("name") == "Goal":
                s["goals"] += 1

        elif etype == "Pass":
            p = e.get("pass", {})
            ptype = (p.get("type") or {}).get("name")
            if p.get("goal_assist"):
                s["assists"] += 1
            if p.get("goal_assist") or p.get("shot_assist"):
                s["key_passes"] += 1
            if ptype == "Throw-in":
                continue
            s["passes_attempted"] += 1
            if "outcome" not in p:  #brak outcome = podanie celne
                s["passes_completed"] += 1
                if ptype is None and is_progressive(e.get("location"), p.get("end_location")):
                    s["progressive_passes"] += 1

        elif etype == "Duel":
            if ((e.get("duel") or {}).get("type") or {}).get("name") == "Tackle":
                s["tackles"] += 1

        elif etype == "Interception":
            s["interceptions"] += 1

        elif etype == "Dribble":
            if ((e.get("dribble") or {}).get("outcome") or {}).get("name") == "Complete":
                s["successful_dribbles"] += 1

        elif etype == "Pressure":
            s["pressures"] += 1

    return stats


def goalkeeper_intervals(lineups: list[dict]) -> list[tuple[int, int, tuple, tuple]]:
    """
    Okresy, w których dany bramkarz stał w bramce: (team_id, player_id, start, koniec)
    Czas jako (okres, sekunda zegara) - dzięki temu doliczony czas 1. połowy (np. 46:30)
    jest poprawnie przed startem 2. połowy (45:00)
    """
    result = []
    for team in lineups:
        for p in team.get("lineup", []):
            for pos in p.get("positions", []):
                if pos["position"] != "Goalkeeper":
                    continue
                start_period = pos.get("from_period") or 1
                start = (start_period, parse_clock(pos["from"]))
                end = ((pos.get("to_period") or start_period), parse_clock(pos["to"])) if pos.get("to") else (99, 10**9)
                result.append((team["team_id"], p["player_id"], start, end))
    return result


def keeper_on_pitch(intervals, team_id: int, moment: tuple) -> int | None:
    for tid, pid, start, end in intervals:
        if tid == team_id and start <= moment < end:
            return pid
    return None


def goalkeeper_stats(events: list[dict], lineups: list[dict]) -> dict[int, Counter]:
    """
    Statystyki bramkarskie w meczu. Strzał rywala przypisuje bramkarzowi,
    który w tym momencie był na boisku (wg lineups), a nie z pola 'player' zdarzenia
    """
    intervals = goalkeeper_intervals(lineups)
    team_ids = {t["team_id"] for t in lineups}
    stats: dict[int, Counter] = defaultdict(Counter)
    conceded_by_team: Counter[int] = Counter()

    for e in events:
        if e.get("period") == SHOOTOUT_PERIOD:
            continue
        moment = (e.get("period", 1), e["minute"] * 60 + e["second"])
        etype = e["type"]["name"]

        if etype == "Shot":
            shooting_team = e["team"]["id"]
            defending = next((t for t in team_ids if t != shooting_team), None)
            shot = e.get("shot", {})
            outcome = (shot.get("outcome") or {}).get("name")
            if outcome == "Goal":
                conceded_by_team[defending] += 1
            gk = keeper_on_pitch(intervals, defending, moment)
            if gk is not None and outcome in ON_TARGET:
                s = stats[gk]
                s["shots_on_target_faced"] += 1
                s["xg_on_target_faced"] += shot.get("statsbomb_xg") or 0.0
                if outcome == "Goal":
                    s["goals_conceded"] += 1
                else:
                    s["saves"] += 1

        elif etype == "Own Goal Against":  #zdarzenie drużyny, która straciła gola
            team = e["team"]["id"]
            conceded_by_team[team] += 1
            gk = keeper_on_pitch(intervals, team, moment)
            if gk is not None:
                stats[gk]["goals_conceded"] += 1

        elif etype == "Goal Keeper" and e.get("player"):
            gtype = (((e.get("goalkeeper") or {}).get("type")) or {}).get("name")
            if gtype == "Collected":
                stats[e["player"]["id"]]["claims"] += 1
            elif gtype == "Keeper Sweeper":
                stats[e["player"]["id"]]["sweeper_actions"] += 1

    #Czyste konto: bramkarz grał cały mecz, a jego drużyna nie straciła gola
    for tid, pid, start, end in intervals:
        if start == (1, 0) and end[0] == 99:
            stats[pid]["full_matches"] += 1
            if conceded_by_team[tid] == 0:
                stats[pid]["clean_sheets"] += 1

    return stats


#Agregacja sezonu
#---------------------------------------------------------------------------

@dataclass
class SeasonPlayer:
    player_id: int
    info: dict
    seconds: int = 0
    matches: int = 0
    positions: Counter = field(default_factory=Counter)
    teams: Counter = field(default_factory=Counter)
    stats: Counter = field(default_factory=Counter)


def build_season(raw: Path, competition_id: int, season_id: int) -> tuple[pd.DataFrame, dict[int, str], str, str]:
    matches_path = raw / "matches" / str(competition_id) / f"{season_id}.json"
    if not matches_path.exists():
        sys.exit(f"Brak {matches_path}. Najpierw uruchom: python etl/download_statsbomb.py")

    matches = json.loads(matches_path.read_text(encoding="utf-8"))
    competition = matches[0]["competition"]["competition_name"]
    season = matches[0]["season"]["season_name"]

    players: dict[int, SeasonPlayer] = {}
    teams: dict[int, str] = {}
    skipped = 0

    for i, m in enumerate(sorted(matches, key=lambda x: x["match_date"]), start=1):
        mid = m["match_id"]
        ev_path, lu_path = raw / "events" / f"{mid}.json", raw / "lineups" / f"{mid}.json"
        if not ev_path.exists() or not lu_path.exists():
            skipped += 1
            continue

        events = json.loads(ev_path.read_text(encoding="utf-8"))
        lineups = json.loads(lu_path.read_text(encoding="utf-8"))

        played = minutes_from_lineups(lineups, match_end_seconds(events))
        counted = stats_from_events(events)
        for pid, gk_counts in goalkeeper_stats(events, lineups).items():
            counted.setdefault(pid, Counter()).update(gk_counts)

        for pid, pm in played.items():
            teams[pm["team_id"]] = pm["team_name"]
            if pm["seconds"] <= 0:
                continue  #rezerwowy, który nie wszedł
            sp = players.setdefault(pid, SeasonPlayer(pid, pm["info"]))
            sp.info = pm["info"]  # najświeższe dane osobowe
            sp.seconds += pm["seconds"]
            sp.matches += 1
            sp.positions.update(pm["positions"])
            sp.teams[pm["team_id"]] += pm["seconds"]
            sp.stats.update(counted.get(pid, Counter()))

        if i % 50 == 0:
            print(f"  przetworzono {i}/{len(matches)} meczów")

    if skipped:
        print(f"UWAGA: pominięto {skipped} meczów bez pobranych plików (uruchom ponownie download).")

    rows = []
    unknown_positions: Counter[str] = Counter()
    for sp in players.values():
        main_position = sp.positions.most_common(1)[0][0]
        group = POSITION_GROUPS.get(main_position)
        if group is None:
            unknown_positions[main_position] += 1
            continue

        info = sp.info
        display = info.get("player_nickname") or info["player_name"]
        first, last = split_name(display)
        country = info.get("country") or {}

        row = {
            "external_id": f"sb:{sp.player_id}",
            "first_name": first,
            "last_name": last,
            "full_name": info["player_name"],
            "nationality": to_polish(country.get("name")),
            "position": group,
            "main_position_sb": main_position,
            "team_external_id": f"sb:{sp.teams.most_common(1)[0][0]}",
            "season": season,
            "competition": competition,
            "matches": sp.matches,
            "minutes": round(sp.seconds / 60),
        }
        for f in STAT_FIELDS:
            row[f] = sp.stats.get(f, 0)
        for f in FLOAT_FIELDS:
            row[f] = round(float(row[f]), 3)
        rows.append(row)

    for pos, n in unknown_positions.items():
        print(f"UWAGA: nieznana pozycja '{pos}' ({n} zawodn.) – dopisz ją do POSITION_GROUPS.")

    unknown_countries = sorted({
        normalize(n) for n in ((sp.info.get("country") or {}).get("name") for sp in players.values()) if n
    } - set(COUNTRIES_PL))
    if unknown_countries:
         print("UWAGA: kraje bez polskiej nazwy (zostają po angielsku) – dopisz je do etl/countries_pl.py:")
         for c in unknown_countries:
             print(f"    {c}")

    df = pd.DataFrame(rows).sort_values(["team_external_id", "last_name"]).reset_index(drop=True)
    return df, teams, competition, season


#Zapis do bazy
#---------------------------------------------------------------------------

def write_to_db(df: pd.DataFrame, teams: dict[int, str], dsn: str) -> None:
    import psycopg  # import tutaj, żeby --no-db działało bez psycopg

    now = datetime.now(timezone.utc)
    with psycopg.connect(dsn) as conn, conn.cursor() as cur:
        cur.execute("SELECT to_regclass('public.players')")
        if cur.fetchone()[0] is None:
            sys.exit("W bazie nie ma tabel. Uruchom najpierw API (docker compose up), żeby utworzyło schemat.")


        # drużyny
        team_ids: dict[str, int] = {}
        for sb_id, name in sorted(teams.items()):
            ext = f"sb:{sb_id}"
            cur.execute(
                """
                INSERT INTO teams (name, short_name, external_id)
                VALUES (%s, %s, %s)
                ON CONFLICT (external_id) DO UPDATE
                   SET name = EXCLUDED.name, short_name = EXCLUDED.short_name
                RETURNING id
                """,
                (name, short_name(name), ext),
            )
            team_ids[ext] = cur.fetchone()[0]

        # zawodnicy + statystyki
        for r in df.itertuples(index=False):
            cur.execute(
                """
                INSERT INTO players (source, external_id, first_name, last_name,
                                     nationality, position, team_id, created_at, updated_at)
                VALUES ('Import', %s, %s, %s, %s, %s, %s, %s, %s)
                ON CONFLICT (source, external_id) DO UPDATE SET
                    first_name = EXCLUDED.first_name, last_name = EXCLUDED.last_name,
                    nationality = EXCLUDED.nationality, position = EXCLUDED.position,
                    team_id = EXCLUDED.team_id, updated_at = EXCLUDED.updated_at
                -- data urodzenia, wzrost, noga, wartość i zdjęcie to pola skauta: import ich nie dotyka
                RETURNING id
                """,
                (
                    r.external_id, r.first_name, r.last_name,
                    none_if_nan(r.nationality), r.position,
                    team_ids[r.team_external_id], now, now,
                ),
            )
            player_id = cur.fetchone()[0]

            cur.execute(
                """
                INSERT INTO player_season_stats (
                    player_id, season, competition, matches, minutes,
                    goals, assists, xg, shots, key_passes,
                    passes_attempted, passes_completed, progressive_passes,
                    tackles, interceptions, successful_dribbles, pressures,
                    shots_on_target_faced, saves, goals_conceded, xg_on_target_faced,
                    full_matches, clean_sheets, claims, sweeper_actions)
                VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s,
                        %s, %s, %s, %s, %s, %s, %s, %s)
                ON CONFLICT (player_id, season, competition) DO UPDATE SET
                    matches = EXCLUDED.matches, minutes = EXCLUDED.minutes,
                    goals = EXCLUDED.goals, assists = EXCLUDED.assists, xg = EXCLUDED.xg,
                    shots = EXCLUDED.shots, key_passes = EXCLUDED.key_passes,
                    passes_attempted = EXCLUDED.passes_attempted,
                    passes_completed = EXCLUDED.passes_completed,
                    progressive_passes = EXCLUDED.progressive_passes,
                    tackles = EXCLUDED.tackles, interceptions = EXCLUDED.interceptions,
                    successful_dribbles = EXCLUDED.successful_dribbles,
                    pressures = EXCLUDED.pressures,
                    shots_on_target_faced = EXCLUDED.shots_on_target_faced,
                    saves = EXCLUDED.saves, goals_conceded = EXCLUDED.goals_conceded,
                    xg_on_target_faced = EXCLUDED.xg_on_target_faced,
                    full_matches = EXCLUDED.full_matches, clean_sheets = EXCLUDED.clean_sheets,
                    claims = EXCLUDED.claims, sweeper_actions = EXCLUDED.sweeper_actions
                """,
                (
                    player_id, r.season, r.competition, int(r.matches), int(r.minutes),
                    int(r.goals), int(r.assists), float(r.xg), int(r.shots), int(r.key_passes),
                    int(r.passes_attempted), int(r.passes_completed), int(r.progressive_passes),
                    int(r.tackles), int(r.interceptions), int(r.successful_dribbles), int(r.pressures),
                    int(r.shots_on_target_faced), int(r.saves), int(r.goals_conceded),
                    float(r.xg_on_target_faced), int(r.full_matches), int(r.clean_sheets),
                    int(r.claims), int(r.sweeper_actions),
                ),
            )
        conn.commit()
    print(f"Zapisano do bazy: {len(team_ids)} drużyn, {len(df)} zawodników ze statystykami.")


def short_name(name: str) -> str:
    letters = [c for c in name.upper() if c.isalpha()]
    return "".join(letters[:3])



def none_if_nan(value):
    if value is None:
        return None
    if isinstance(value, float) and math.isnan(value):
        return None
    return int(value) if isinstance(value, float) and value.is_integer() else value


#---------------------------------------------------------------------------

def main() -> int:
    ap = argparse.ArgumentParser(description="ETL StatsBomb Open Data -> PostgreSQL")
    ap.add_argument("--competition", type=int, default=2, help="competition_id (2 = Premier League)")
    ap.add_argument("--season", type=int, default=27)
    ap.add_argument("--raw", type=Path, default=DEFAULT_RAW)
    ap.add_argument("--out", type=Path, default=DEFAULT_PROCESSED)
    ap.add_argument("--db", default=os.environ.get("DATABASE_URL", DEFAULT_DB))
    ap.add_argument("--no-db", action="store_true", help="tylko CSV, bez zapisu do bazy")
    args = ap.parse_args()

    print("Przetwarzam mecze...")
    df, teams, competition, season = build_season(args.raw, args.competition, args.season)
    print(f"{competition} {season}: {len(teams)} drużyn, {len(df)} zawodników z minutami > 0")

    args.out.mkdir(parents=True, exist_ok=True)
    csv_path = args.out / f"player_season_{args.competition}_{args.season}.csv"
    df.to_csv(csv_path, index=False, encoding="utf-8")
    print(f"CSV: {csv_path}")

    print("\nPodsumowanie (kontrola poprawności):")
    print(f"  zawodnicy z >= 450 min: {(df.minutes >= 450).sum()}")
    print(f"  suma goli: {df.goals.sum()}, suma xG: {df.xg.sum():.1f}")
    print("  liczba zawodników na pozycjach:")
    for pos, n in df.position.value_counts().items():
        print(f"    {pos:<22}{n}")
    gk = df[(df.position == "Goalkeeper") & (df.minutes >= 900)].copy()
    if len(gk):
        gk["save_pct"] = (100 * gk.saves / gk.shots_on_target_faced.clip(lower=1)).round(1)
        print("  bramkarze (min. 900 min) – najwięcej czystych kont:")
        print(gk.nlargest(5, "clean_sheets")[["last_name", "clean_sheets", "goals_conceded", "save_pct", "minutes"]].to_string(index=False))
    top = df.nlargest(5, "goals")[["first_name", "last_name", "goals", "xg", "minutes"]]
    print("  najlepsi strzelcy:")
    print(top.to_string(index=False))

    if not args.no_db:
        write_to_db(df, teams, args.db)
    return 0


if __name__ == "__main__":
    sys.exit(main())
