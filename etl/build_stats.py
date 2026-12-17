"""
Buduje statystyki zawodnik × mecz i zawodnik × sezon z pobranych plików StatsBomb Open Data
i zapisuje je do PostgreSQL (tabele teams, players, player_season_stats, matches, player_match_stats)

Kroki:
  1. Lista meczów z matches/{competition}/{season}.json.
  2. Dla każdego meczu (osobno, żeby nie trzymać całego sezonu w pamięci):
     - lineups -> minuty gry każdego zawodnika i pozycje (z czasem gry na każdej,
       z doliczonym czasem 1. połowy i z uwzględnieniem czerwonych kartek),
     - events  -> zliczenia zdarzeń (strzały, xG, podania, odbiory...).
  3. Zapamiętanie statystyk z każdego meczu (historia meczów) i agregacja do sezonu:
     sumy + minuty (minuty sezonu = suma zaokrąglonych minut z meczów, więc mecze sumują się do sezonu).
     Wartości /90 i percentyle liczy API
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

#szczegółowa pozycja StatsBomb
#(percentyle i radar liczone w 8 grupach z POSITION_GROUPS)
POSITION_LABELS_PL: dict[str, str] = {
    "Goalkeeper": "Bramkarz",
    "Right Back": "Prawy obrońca",
    "Left Back": "Lewy obrońca",
    "Right Wing Back": "Prawy wahadłowy",
    "Left Wing Back": "Lewy wahadłowy",
    "Center Back": "Środkowy obrońca",
    "Right Center Back": "Prawy środkowy obrońca",
    "Left Center Back": "Lewy środkowy obrońca",
    "Center Defensive Midfield": "Defensywny pomocnik",
    "Right Defensive Midfield": "Prawy defensywny pomocnik",
    "Left Defensive Midfield": "Lewy defensywny pomocnik",
    "Center Midfield": "Środkowy pomocnik",
    "Right Center Midfield": "Prawy środkowy pomocnik",
    "Left Center Midfield": "Lewy środkowy pomocnik",
    "Center Attacking Midfield": "Ofensywny pomocnik",
    "Right Attacking Midfield": "Prawy ofensywny pomocnik",
    "Left Attacking Midfield": "Lewy ofensywny pomocnik",
    "Right Midfield": "Prawy pomocnik",
    "Left Midfield": "Lewy pomocnik",
    "Right Wing": "Prawy skrzydłowy",
    "Left Wing": "Lewy skrzydłowy",
    "Center Forward": "Środkowy napastnik",
    "Right Center Forward": "Prawy napastnik",
    "Left Center Forward": "Lewy napastnik",
    "Secondary Striker": "Cofnięty napastnik",
}

STAT_FIELDS = [
    "goals", "assists", "xg", "xa", "shots", "shots_on_target", "key_passes",
    "penalty_goals", "penalty_xg",
    "passes_attempted", "passes_completed", "progressive_passes", "progressive_carries",
    "passes_into_box", "crosses", "crosses_completed",
    "tackles", "tackles_won", "interceptions", "successful_dribbles", "pressures",
    "aerials_won", "aerials_lost", "clearances", "blocks", "ball_recoveries", "ball_losses",
    "yellow_cards", "red_cards",
    # bramkarskie
    "shots_on_target_faced", "saves", "goals_conceded", "xg_on_target_faced", "xg_faced",
    "full_matches", "clean_sheets", "claims", "sweeper_actions",
]
FLOAT_FIELDS = {"xg", "xa", "penalty_xg", "xg_on_target_faced", "xg_faced"}

ON_TARGET = {"Goal", "Saved", "Saved to Post"}
TACKLE_WON = {"Won", "Success In Play", "Success Out"}
#podania z gry (bez stałych fragmentów): brak typu, odbiór piłki, przechwyt
OPEN_PLAY_PASS = {None, "Recovery", "Interception"}
#kartki oznaczające wykluczenie z gry
SENDING_OFF = {"Red Card", "Second Yellow"}
#pojedynek w powietrzu wygrany jest flagą aerial_won w zdarzeniu, które po nim nastąpiło
AERIAL_WON_IN = ("pass", "clearance", "shot", "miscontrol")
#minimalna długość progresywnego prowadzenia piłki (jardy)
MIN_CARRY_LENGTH = 5.0

PITCH_GOAL = (120.0, 40.0)  #środek bramki rywala (boisko 120 × 80)
SHOOTOUT_PERIOD = 5         #rzuty karne po dogrywce – nie wliczam


#Pomocnicze
#---------------------------------------------------------------------------

def parse_clock(value: str) -> int:
    """'67:30' -> 4050 sekund (zegar meczowy StatsBomb, ciągły przez całe spotkanie)"""
    minutes, seconds = value.split(":")
    return int(minutes) * 60 + int(seconds)


#Początek okresu gry na zegarze ciągłym StatsBomb (2. połowa startuje od 45:00 niezależnie od doliczonego czasu)
PERIOD_START = {1: 0, 2: 45 * 60, 3: 90 * 60, 4: 105 * 60}


def period_ends(events: list[dict]) -> dict[int, int]:
    """Koniec każdego okresu gry (sekunda zegara) = jego najpóźniejsze zdarzenie, bez serii karnych"""
    ends: dict[int, int] = {}
    for e in events:
        period = e.get("period", 1)
        if period >= SHOOTOUT_PERIOD:
            continue
        t = e["minute"] * 60 + e["second"]
        ends[period] = max(ends.get(period, 0), t)
    return ends or {1: 45 * 60, 2: 90 * 60}


def played_seconds(start: tuple[int, int], stop: tuple[int, int], ends: dict[int, int]) -> int:
    """
    Czas gry między dwoma momentami (okres, sekunda zegara).
    Liczony osobno w każdym okresie, więc doliczony czas 1. połowy nie ginie
    """
    total = 0
    for period in range(start[0], stop[0] + 1):
        a = start[1] if period == start[0] else PERIOD_START.get(period, 0)
        b = stop[1] if period == stop[0] else ends.get(period, a)
        total += max(0, b - a)
    return total


def sending_offs(lineups: list[dict]) -> dict[int, tuple[int, int]]:
    """Moment wykluczenia (czerwona / druga żółta) każdego zawodnika: player_id -> (okres, sekunda)"""
    result: dict[int, tuple[int, int]] = {}
    for team in lineups:
        for p in team.get("lineup", []):
            for card in p.get("cards", []):
                if card.get("card_type") in SENDING_OFF:
                    moment = (card.get("period") or 1, parse_clock(card["time"]))
                    result[p["player_id"]] = min(result.get(p["player_id"], moment), moment)
    return result


def position_spans(lineups: list[dict], events: list[dict]) -> list[dict]:
    """
    Odcinki gry na pozycjach: team_id, player_id, pozycja, start, stop (okres, sekunda)
    i open_end (grał do końcowego gwizdka).
    StatsBomb przy czerwonej kartce zostawia "to" = null i end_reason "Final Whistle",
    dlatego koniec odcinka wyznacza moment wykluczenia z pola "cards"
    """
    ends = period_ends(events)
    last_period = max(ends)
    off = sending_offs(lineups)
    spans = []
    for team in lineups:
        for p in team.get("lineup", []):
            for pos in p.get("positions", []):
                start_period = pos.get("from_period") or 1
                if start_period >= SHOOTOUT_PERIOD:
                    continue
                start = (start_period, parse_clock(pos["from"]))
                open_end = False
                if pos.get("to"):
                    stop = (min(pos.get("to_period") or start_period, last_period), parse_clock(pos["to"]))
                elif p["player_id"] in off:
                    stop = off[p["player_id"]]
                else:
                    stop = (last_period, ends[last_period])
                    open_end = True
                spans.append({
                    "team_id": team["team_id"], "player_id": p["player_id"], "position": pos["position"],
                    "start": start, "stop": stop, "open_end": open_end, "ends": ends,
                })
    return spans


def is_progressive(start: list[float] | None, end: list[float] | None) -> bool:
    """
    Podanie progresywne (przyjęta definicja, tylko podania z gry):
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


def is_progressive_carry(start: list[float] | None, end: list[float] | None) -> bool:
    """Prowadzenie progresywne: ta sama reguła co podanie progresywne + min. 5 jardów długości"""
    return is_progressive(start, end) and math.dist(start[:2], end[:2]) >= MIN_CARRY_LENGTH


def in_box(location: list[float] | None) -> bool:
    """Pole karne rywala (boisko StatsBomb 120 × 80: x >= 102, 18 <= y <= 62)"""
    return bool(location) and location[0] >= 102 and 18 <= location[1] <= 62


def split_name(display: str) -> tuple[str, str]:
    """'Kevin De Bruyne' -> ('Kevin', 'De Bruyne'); 'Naldo' -> ('', 'Naldo')"""
    parts = display.split()
    if len(parts) <= 1:
        return "", display.strip()
    return parts[0], " ".join(parts[1:])


#Przetwarzanie jednego meczu
#---------------------------------------------------------------------------

def minutes_from_lineups(lineups: list[dict], spans: list[dict]) -> dict[int, dict]:
    """Czas gry (sekundy) i pozycje każdego zawodnika w meczu"""
    result: dict[int, dict] = {}
    for team in lineups:
        for p in team.get("lineup", []):
            result[p["player_id"]] = {
                "team_id": team["team_id"],
                "team_name": team["team_name"],
                "seconds": 0,
                "positions": Counter(),
                "info": p,
            }
    for s in spans:
        dur = played_seconds(s["start"], s["stop"], s["ends"])
        result[s["player_id"]]["seconds"] += dur
        result[s["player_id"]]["positions"][s["position"]] += dur
    return result


def stats_from_events(events: list[dict]) -> dict[int, Counter]:
    """Zliczenia zdarzeń per zawodnik w jednym meczu."""
    stats: dict[int, Counter] = defaultdict(Counter)
    #xG strzałów po id - do xA (xG strzału przypisane podaniu, które go poprzedziło)
    shot_xg = {e["id"]: (e.get("shot") or {}).get("statsbomb_xg") or 0.0
               for e in events if e["type"]["name"] == "Shot"}
    for e in events:
        if e.get("period") == SHOOTOUT_PERIOD:
            continue
        player = e.get("player")
        if not player:
            continue
        s = stats[player["id"]]
        etype = e["type"]["name"]

        if any((e.get(k) or {}).get("aerial_won") for k in AERIAL_WON_IN):
            s["aerials_won"] += 1

        if etype == "Shot":
            shot = e.get("shot", {})
            xg = shot.get("statsbomb_xg") or 0.0
            goal = (shot.get("outcome") or {}).get("name") == "Goal"
            s["shots"] += 1
            s["xg"] += xg
            s["goals"] += goal
            if (shot.get("outcome") or {}).get("name") in ON_TARGET:
                s["shots_on_target"] += 1
            if (shot.get("type") or {}).get("name") == "Penalty":
                s["penalty_xg"] += xg
                s["penalty_goals"] += goal

        elif etype == "Pass":
            p = e.get("pass", {})
            ptype = (p.get("type") or {}).get("name")
            if p.get("goal_assist"):
                s["assists"] += 1
            if p.get("goal_assist") or p.get("shot_assist"):
                s["key_passes"] += 1
            if p.get("assisted_shot_id") in shot_xg:
                s["xa"] += shot_xg[p["assisted_shot_id"]]
            if ptype == "Throw-in":
                continue
            completed = "outcome" not in p  #brak outcome = podanie celne
            open_play = ptype in OPEN_PLAY_PASS
            s["passes_attempted"] += 1
            if open_play and p.get("cross"):
                s["crosses"] += 1
                s["crosses_completed"] += completed
            if completed:
                s["passes_completed"] += 1
                if open_play and is_progressive(e.get("location"), p.get("end_location")):
                    s["progressive_passes"] += 1
                if open_play and in_box(p.get("end_location")) and not in_box(e.get("location")):
                    s["passes_into_box"] += 1

        elif etype == "Duel":
            duel = e.get("duel") or {}
            if (duel.get("type") or {}).get("name") == "Aerial Lost":
                s["aerials_lost"] += 1
            if (duel.get("type") or {}).get("name") == "Tackle":
                s["tackles"] += 1
                if (duel.get("outcome") or {}).get("name") in TACKLE_WON:
                    s["tackles_won"] += 1

        elif etype == "Interception":
            s["interceptions"] += 1

        elif etype == "Dribble":
            if ((e.get("dribble") or {}).get("outcome") or {}).get("name") == "Complete":
                s["successful_dribbles"] += 1

        elif etype == "Pressure":
            s["pressures"] += 1

        elif etype == "Carry":
            if is_progressive_carry(e.get("location"), (e.get("carry") or {}).get("end_location")):
                s["progressive_carries"] += 1

        elif etype == "Clearance":
            s["clearances"] += 1

        elif etype == "Block":
            s["blocks"] += 1

        elif etype == "Ball Recovery":
            if not (e.get("ball_recovery") or {}).get("recovery_failure"):  #tylko udane
                s["ball_recoveries"] += 1

        elif etype in ("Dispossessed", "Miscontrol"):
            s["ball_losses"] += 1

    return stats


def cards_from_lineups(lineups: list[dict]) -> dict[int, Counter]:
    """Kartki z lineups: żółta = "Yellow Card", czerwona = "Red Card" lub "Second Yellow" (druga żółta)"""
    stats: dict[int, Counter] = defaultdict(Counter)
    for team in lineups:
        for p in team.get("lineup", []):
            for card in p.get("cards", []):
                ctype = card.get("card_type")
                if ctype == "Yellow Card":
                    stats[p["player_id"]]["yellow_cards"] += 1
                elif ctype in SENDING_OFF:
                    stats[p["player_id"]]["red_cards"] += 1
    return stats


def goalkeeper_intervals(spans: list[dict]) -> list[tuple[int, int, tuple, tuple]]:
    """
    Okresy, w których dany bramkarz stał w bramce: (team_id, player_id, start, koniec)
    Czas jako (okres, sekunda zegara) - dzięki temu doliczony czas 1. połowy (np. 46:30)
    jest poprawnie przed startem 2. połowy (45:00).
    Gra do końcowego gwizdka = koniec (99, ...), żeby objąć też zdarzenia z ostatniej sekundy
    """
    return [
        (s["team_id"], s["player_id"], s["start"], (99, 10**9) if s["open_end"] else s["stop"])
        for s in spans if s["position"] == "Goalkeeper"
    ]


def keeper_on_pitch(intervals, team_id: int, moment: tuple) -> int | None:
    for tid, pid, start, end in intervals:
        if tid == team_id and start <= moment < end:
            return pid
    return None


def goalkeeper_stats(events: list[dict], lineups: list[dict], spans: list[dict]) -> dict[int, Counter]:
    """
    Statystyki bramkarskie w meczu. Strzał rywala przypisuje bramkarzowi,
    który w tym momencie był na boisku (wg lineups), a nie z pola 'player' zdarzenia
    """
    intervals = goalkeeper_intervals(spans)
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
            if gk is not None:
                #xG wszystkich strzałów rywala (łącznie z zablokowanymi i niecelnymi)
                stats[gk]["xg_faced"] += shot.get("statsbomb_xg") or 0.0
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
    minutes: int = 0
    matches: int = 0
    positions: Counter = field(default_factory=Counter)
    teams: Counter = field(default_factory=Counter)
    stats: Counter = field(default_factory=Counter)


@dataclass
class SeasonData:
    players: pd.DataFrame        #zawodnik × sezon (player_season_stats)
    teams: dict[int, str]
    competition: str
    season: str
    matches: pd.DataFrame        #mecz (matches)
    player_matches: pd.DataFrame #zawodnik × mecz (player_match_stats)


def match_row(m: dict) -> dict:
    """Wiersz tabeli matches z pliku matches/{competition}/{season}.json"""
    return {
        "external_id": f"sb:{m['match_id']}",
        "season": m["season"]["season_name"],
        "competition": m["competition"]["competition_name"],
        "match_date": m["match_date"],
        "match_week": m.get("match_week"),
        "home_team_external_id": f"sb:{m['home_team']['home_team_id']}",
        "away_team_external_id": f"sb:{m['away_team']['away_team_id']}",
        "home_score": m["home_score"],
        "away_score": m["away_score"],
    }


def player_match_row(player_id: int, match_id: int, pm: dict, minutes: int, counted: Counter) -> dict:
    """Wiersz tabeli player_match_stats: minuty, pozycja w meczu i te same statystyki co w sezonie"""
    main_position = pm["positions"].most_common(1)[0][0]
    starting = any(pos.get("start_reason") == "Starting XI" for pos in pm["info"].get("positions", []))
    row = {
        "player_external_id": f"sb:{player_id}",
        "match_external_id": f"sb:{match_id}",
        "team_external_id": f"sb:{pm['team_id']}",
        "minutes": minutes,
        "started": starting,
        "position": POSITION_LABELS_PL.get(main_position, main_position),
    }
    for f in STAT_FIELDS:
        row[f] = counted.get(f, 0)
    for f in FLOAT_FIELDS:
        row[f] = round(float(row[f]), 3)
    return row


def build_season(raw: Path, competition_id: int, season_id: int) -> SeasonData:
    matches_path = raw / "matches" / str(competition_id) / f"{season_id}.json"
    if not matches_path.exists():
        sys.exit(f"Brak {matches_path}. Najpierw uruchom: python etl/download_statsbomb.py")

    matches = json.loads(matches_path.read_text(encoding="utf-8"))
    competition = matches[0]["competition"]["competition_name"]
    season = matches[0]["season"]["season_name"]

    players: dict[int, SeasonPlayer] = {}
    teams: dict[int, str] = {}
    match_rows: list[dict] = []         #jeden wiersz na mecz (tabela matches)
    player_match_rows: list[dict] = []  #zawodnik × mecz (tabela player_match_stats)
    skipped = 0

    for i, m in enumerate(sorted(matches, key=lambda x: x["match_date"]), start=1):
        mid = m["match_id"]
        ev_path, lu_path = raw / "events" / f"{mid}.json", raw / "lineups" / f"{mid}.json"
        if not ev_path.exists() or not lu_path.exists():
            skipped += 1
            continue

        events = json.loads(ev_path.read_text(encoding="utf-8"))
        lineups = json.loads(lu_path.read_text(encoding="utf-8"))

        spans = position_spans(lineups, events)
        played = minutes_from_lineups(lineups, spans)
        counted = stats_from_events(events)
        for pid, gk_counts in goalkeeper_stats(events, lineups, spans).items():
            counted.setdefault(pid, Counter()).update(gk_counts)
        for pid, card_counts in cards_from_lineups(lineups).items():
            counted.setdefault(pid, Counter()).update(card_counts)

        match_rows.append(match_row(m))

        for pid, pm in played.items():
            teams[pm["team_id"]] = pm["team_name"]
            if pm["seconds"] <= 0:
                continue  #rezerwowy, który nie wszedł
            minutes = round(pm["seconds"] / 60)
            player_match_rows.append(player_match_row(pid, mid, pm, minutes, counted.get(pid, Counter())))

            sp = players.setdefault(pid, SeasonPlayer(pid, pm["info"]))
            sp.info = pm["info"]  #najświeższe dane osobowe
            sp.seconds += pm["seconds"]
            sp.minutes += minutes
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
        unknown = [pos for pos in sp.positions if pos not in POSITION_GROUPS]
        if unknown:
            unknown_positions.update(unknown)
            continue
        #grupa w której zawodnik grał najwięcej minut łącznie (np. RB + RWB = FullBack)
        by_group: Counter[str] = Counter()
        for pos, sec in sp.positions.items():
            by_group[POSITION_GROUPS[pos]] += sec
        group = by_group.most_common(1)[0][0]
        #szczegółowa pozycja = najwięcej minut w obrębie wybranej grupy
        detailed = max((pos for pos in sp.positions if POSITION_GROUPS[pos] == group), key=sp.positions.__getitem__)

        info = sp.info
        #StatsBomb podwaja apostrofy w nazwiskach (O''Neil), przywracanie pojedynczego
        display = (info.get("player_nickname") or info["player_name"]).replace("''", "'")
        first, last = split_name(display)
        country = info.get("country") or {}

        row = {
            "external_id": f"sb:{sp.player_id}",
            "first_name": first,
            "last_name": last,
            "full_name": info["player_name"].replace("''", "'"),
            "nationality": to_polish(country.get("name")),
            "position": group,
            "detailed_position": POSITION_LABELS_PL.get(detailed, detailed),
            "main_position_sb": detailed,
            "team_external_id": f"sb:{sp.teams.most_common(1)[0][0]}",
            "season": season,
            "competition": competition,
            "matches": sp.matches,
            "minutes": sp.minutes,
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
    #historia meczów tylko dla zawodników, którzy trafili do tabeli players (bez nieznanych pozycji)
    pm_df = pd.DataFrame(player_match_rows)
    pm_df = pm_df[pm_df.player_external_id.isin(df.external_id)].reset_index(drop=True)
    return SeasonData(df, teams, competition, season, pd.DataFrame(match_rows), pm_df)


def check_match_totals(data: SeasonData) -> int:
    """
    Kontrola: suma statystyk z meczów = statystyki sezonu (dla każdego zawodnika i każdej kolumny).
    xG itp. porównywane z tolerancją, bo każdy mecz jest zaokrąglany do 3 miejsc
    """
    pm = data.player_matches
    sums = pm.groupby("player_external_id")[["minutes", *STAT_FIELDS]].sum()
    sums["matches"] = pm.groupby("player_external_id").size()
    season = data.players.set_index("external_id")[["matches", "minutes", *STAT_FIELDS]]
    diff = (sums.reindex(season.index).fillna(0) - season).abs()
    bad = 0
    for col in diff.columns:
        tolerance = 0.01 if col in FLOAT_FIELDS else 0
        n = int((diff[col] > tolerance).sum())
        if n:
            bad += n
            print(f"  UWAGA: kolumna {col}: {n} zawodników z inną sumą meczów niż sezon")
    if not bad:
        print(f"  historia meczów: {len(pm)} wierszy, suma meczów = sezon dla wszystkich kolumn")
    return bad


#Zapis do bazy
#---------------------------------------------------------------------------

#kolumny player_season_stats zapisywane przez ETL (nazwy = kolumny w bazie, snake_case z EF Core).
#SQL budowany z listy stałych nazw (nie z danych wejściowych), więc nie ma ryzyka SQL injection,
#a dodanie statystyki to dopisanie jej do STAT_FIELDS
STATS_COLUMNS = ["matches", "minutes", *STAT_FIELDS]
STATS_UPSERT_SQL = f"""
    INSERT INTO player_season_stats (player_id, season, competition, {", ".join(STATS_COLUMNS)})
    VALUES ({", ".join(["%s"] * (3 + len(STATS_COLUMNS)))})
    ON CONFLICT (player_id, season, competition) DO UPDATE SET
        {", ".join(f"{c} = EXCLUDED.{c}" for c in STATS_COLUMNS)}
"""


#historia meczów: te same statystyki co sezon + minuty, wyjście w pierwszym składzie i pozycja w meczu
MATCH_STATS_COLUMNS = ["minutes", "started", "position", *STAT_FIELDS]
MATCH_STATS_UPSERT_SQL = f"""
    INSERT INTO player_match_stats (player_id, match_id, team_id, {", ".join(MATCH_STATS_COLUMNS)})
    VALUES ({", ".join(["%s"] * (3 + len(MATCH_STATS_COLUMNS)))})
    ON CONFLICT (player_id, match_id) DO UPDATE SET
        team_id = EXCLUDED.team_id, {", ".join(f"{c} = EXCLUDED.{c}" for c in MATCH_STATS_COLUMNS)}
"""


def write_to_db(data: SeasonData, dsn: str) -> None:
    import psycopg  # import tutaj, żeby --no-db działało bez psycopg

    df, teams = data.players, data.teams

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

        #zawodnicy + statystyki
        player_ids: dict[str, int] = {}
        for r in df.itertuples(index=False):
            cur.execute(
                """
                INSERT INTO players (source, external_id, first_name, last_name,
                                     nationality, position, detailed_position, team_id, created_at, updated_at)
                VALUES ('Import', %s, %s, %s, %s, %s, %s, %s, %s, %s)
                ON CONFLICT (source, external_id) DO UPDATE SET
                    first_name = EXCLUDED.first_name, last_name = EXCLUDED.last_name,
                    nationality = EXCLUDED.nationality, position = EXCLUDED.position,
                    detailed_position = EXCLUDED.detailed_position,
                    team_id = EXCLUDED.team_id, updated_at = EXCLUDED.updated_at
                -- data urodzenia, wzrost, noga, wartość i zdjęcie to pola skauta: import ich nie dotyka
                RETURNING id
                """,
                (
                    r.external_id, r.first_name, r.last_name,
                    none_if_nan(r.nationality), r.position, r.detailed_position,
                    team_ids[r.team_external_id], now, now,
                ),
            )
            player_id = cur.fetchone()[0]
            player_ids[r.external_id] = player_id

            cur.execute(STATS_UPSERT_SQL, (
                player_id, r.season, r.competition,
                *(float(getattr(r, c)) if c in FLOAT_FIELDS else int(getattr(r, c)) for c in STATS_COLUMNS),
            ))

        #mecze
        match_ids: dict[str, int] = {}
        for m in data.matches.itertuples(index=False):
            cur.execute(
                """
                INSERT INTO matches (external_id, season, competition, match_date, match_week,
                                     home_team_id, away_team_id, home_score, away_score)
                VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s)
                ON CONFLICT (external_id) DO UPDATE SET
                    season = EXCLUDED.season, competition = EXCLUDED.competition,
                    match_date = EXCLUDED.match_date, match_week = EXCLUDED.match_week,
                    home_team_id = EXCLUDED.home_team_id, away_team_id = EXCLUDED.away_team_id,
                    home_score = EXCLUDED.home_score, away_score = EXCLUDED.away_score
                RETURNING id
                """,
                (
                    m.external_id, m.season, m.competition, m.match_date, none_if_nan(m.match_week),
                    team_ids[m.home_team_external_id], team_ids[m.away_team_external_id],
                    int(m.home_score), int(m.away_score),
                ),
            )
            match_ids[m.external_id] = cur.fetchone()[0]

        #historia meczów zawodników
        for r in data.player_matches.itertuples(index=False):
            cur.execute(MATCH_STATS_UPSERT_SQL, (
                player_ids[r.player_external_id], match_ids[r.match_external_id], team_ids[r.team_external_id],
                *(match_stat_value(c, getattr(r, c)) for c in MATCH_STATS_COLUMNS),
            ))
        conn.commit()
    print(f"Zapisano do bazy: {len(team_ids)} drużyn, {len(df)} zawodników ze statystykami, "
          f"{len(match_ids)} meczów, {len(data.player_matches)} wierszy historii meczów.")


def match_stat_value(column: str, value):
    """Typ wartości dla psycopg: bool / tekst / float / int"""
    if column == "started":
        return bool(value)
    if column == "position":
        return str(value)
    return float(value) if column in FLOAT_FIELDS else int(value)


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
    data = build_season(args.raw, args.competition, args.season)
    df = data.players
    print(f"{data.competition} {data.season}: {len(data.teams)} drużyn, {len(df)} zawodników z minutami > 0")

    args.out.mkdir(parents=True, exist_ok=True)
    csv_path = args.out / f"player_season_{args.competition}_{args.season}.csv"
    df.to_csv(csv_path, index=False, encoding="utf-8")
    print(f"CSV: {csv_path}")

    print("\nPodsumowanie (kontrola poprawności):")
    check_match_totals(data)
    print(f"  zawodnicy z >= 450 min: {(df.minutes >= 450).sum()}")
    print(f"  suma goli: {df.goals.sum()}, suma xG: {df.xg.sum():.1f}")
    print("  liczba zawodników na pozycjach:")
    for pos, n in df.position.value_counts().items():
        print(f"    {pos:<22}{n}")
    gk = df[(df.position == "Goalkeeper") & (df.minutes >= 900)].copy()
    if len(gk):
        gk["save_pct"] = (100 * gk.saves / gk.shots_on_target_faced.clip(lower=1)).round(1)
        gk["prevented_p90"] = ((gk.xg_faced - (gk.shots_on_target_faced - gk.saves)) / gk.minutes * 90).round(2)
        print("  bramkarze (min. 900 min) – najwięcej czystych kont:")
        print(gk.nlargest(5, "clean_sheets")[["last_name", "clean_sheets", "goals_conceded", "save_pct", "prevented_p90", "minutes"]].to_string(index=False))
        print(f"  liga: xG strzałów rywali {gk.xg_faced.sum():.1f} vs gole po strzałach {(gk.shots_on_target_faced - gk.saves).sum()} (powinny być zbliżone)")
    top = df.nlargest(5, "goals")[["first_name", "last_name", "goals", "xg", "minutes"]]
    print("  najlepsi strzelcy:")
    print(top.to_string(index=False))

    if not args.no_db:
        write_to_db(data, args.db)
    return 0


if __name__ == "__main__":
    sys.exit(main())

