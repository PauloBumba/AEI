"""Catálogo administrável de fontes monitorizadas (spec §3)."""
from __future__ import annotations
import json, sqlite3
from dataclasses import dataclass, asdict
from .models import Platform

@dataclass
class MonitorTarget:
    platform: Platform
    kind: str            # page|channel|profile|term|keyword|event|theme
    reference: str       # page id, canal id, termo...
    display_name: str | None = None
    candidate_ref: str | None = None   # associação — NÃO implica apoio
    party_ref: str | None = None
    topic_ref: str | None = None
    active: bool = True
    id: int | None = None

class MonitorCatalog:
    def __init__(self, db_path: str):
        self.db = db_path
        with sqlite3.connect(db_path) as c:
            c.execute("""CREATE TABLE IF NOT EXISTS monitor_targets(
                id INTEGER PRIMARY KEY AUTOINCREMENT, platform TEXT, kind TEXT,
                reference TEXT, display_name TEXT, candidate_ref TEXT,
                party_ref TEXT, topic_ref TEXT, active INTEGER DEFAULT 1)""")

    def add(self, t: MonitorTarget) -> int:
        with sqlite3.connect(self.db) as c:
            cur = c.execute("""INSERT INTO monitor_targets(platform,kind,reference,display_name,candidate_ref,party_ref,topic_ref,active)
                VALUES(?,?,?,?,?,?,?,?)""",
                (t.platform.value, t.kind, t.reference, t.display_name,
                 t.candidate_ref, t.party_ref, t.topic_ref, int(t.active)))
            return cur.lastrowid

    def list(self, platform: Platform | None = None, active_only: bool = True) -> list[MonitorTarget]:
        q = "SELECT * FROM monitor_targets"
        cond, params = [], []
        if platform: cond.append("platform=?"); params.append(platform.value)
        if active_only: cond.append("active=1")
        if cond: q += " WHERE " + " AND ".join(cond)
        with sqlite3.connect(self.db) as c:
            cols = [d[0] for d in c.execute(q + " LIMIT 0", params).description]
            return [MonitorTarget(**dict(zip(cols, row))) for row in c.execute(q, params)]

    def export(self) -> str:
        return json.dumps([asdict(t) for t in self.list(active_only=False)], indent=2, default=str)
