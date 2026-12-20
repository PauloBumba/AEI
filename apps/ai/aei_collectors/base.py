"""Framework base dos coletores (spec §1 e §6)."""
from __future__ import annotations
import logging, time, sqlite3
from abc import ABC, abstractmethod
from datetime import datetime, timezone
from typing import Iterator
from tenacity import retry, stop_after_attempt, wait_exponential, retry_if_exception_type
import httpx
from .models import Platform, SocialContent
from .config import settings

logger = logging.getLogger("aei.collector")

class CollectionError(Exception):
    """Erro de coleta — vai para collection.failed e run history."""

class RequiresCredentials(CollectionError):
    """Plataforma sem credenciais/aprovação — reportado honestamente."""

class BaseCollector(ABC):
    platform: Platform
    rate_limit_per_min: int = settings.default_rate_limit_per_min

    def __init__(self, state_db: str | None = None):
        self._state_db = state_db or settings.state_db_path
        self._last_request = 0.0
        self._init_db()

    # ---------- estado ----------
    def _init_db(self):
        with sqlite3.connect(self._state_db) as c:
            c.execute("""CREATE TABLE IF NOT EXISTS collector_runs(
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                platform TEXT, source_ref TEXT, started_at TEXT, finished_at TEXT,
                status TEXT, items_collected INTEGER, items_new INTEGER,
                error TEXT)""")
            c.execute("""CREATE TABLE IF NOT EXISTS seen_content(
                platform TEXT, content_hash TEXT, first_seen TEXT,
                PRIMARY KEY(platform, content_hash))""")
            c.execute("""CREATE TABLE IF NOT EXISTS collector_state(
                platform TEXT PRIMARY KEY, last_run_at TEXT, last_status TEXT)""")

    def _rate_limit(self):
        interval = 60.0 / max(self.rate_limit_per_min, 1)
        elapsed = time.monotonic() - self._last_request
        if elapsed < interval:
            time.sleep(interval - elapsed)
        self._last_request = time.monotonic()

    def _is_new(self, item: SocialContent) -> bool:
        with sqlite3.connect(self._state_db) as c:
            cur = c.execute("SELECT 1 FROM seen_content WHERE platform=? AND content_hash=?",
                            (self.platform.value, item.content_hash))
            if cur.fetchone():
                return False
            c.execute("INSERT OR IGNORE INTO seen_content VALUES(?,?,?)",
                      (self.platform.value, item.content_hash, datetime.now(timezone.utc).isoformat()))
            return True

    def _record_run(self, source_ref, started, status, collected, new, error=None):
        with sqlite3.connect(self._state_db) as c:
            c.execute("INSERT INTO collector_runs(platform,source_ref,started_at,finished_at,status,items_collected,items_new,error) VALUES(?,?,?,?,?,?,?,?)",
                      (self.platform.value, source_ref, started.isoformat(),
                       datetime.now(timezone.utc).isoformat(), status, collected, new, error))
            c.execute("INSERT OR REPLACE INTO collector_state(platform,last_run_at,last_status) VALUES(?,?,?)",
                      (self.platform.value, datetime.now(timezone.utc).isoformat(), status))

    # ---------- HTTP ----------
    @retry(stop=stop_after_attempt(settings.max_retries),
           wait=wait_exponential(multiplier=1, min=1, max=30),
           retry=retry_if_exception_type((httpx.HTTPError, CollectionError)))
    def _get(self, url: str, **kwargs) -> httpx.Response:
        self._rate_limit()
        with httpx.Client(timeout=30.0) as client:
            r = client.get(url, **kwargs)
            if r.status_code == 429:
                raise CollectionError(f"rate limited por {self.platform.value}")
            r.raise_for_status()
            return r

    # ---------- contrato ----------
    @abstractmethod
    def is_configured(self) -> bool:
        """True se credenciais/permissões disponíveis."""

    @abstractmethod
    def collect(self, source_ref: str, cursor: str | None = None) -> Iterator[tuple[SocialContent, str | None]]:
        """Itera (SocialContent, next_cursor). Levanta RequiresCredentials se não configurado."""

    def run(self, source_ref: str, cursor: str | None = None) -> dict:
        """Executa coleta com histórico, dedup e métricas."""
        started = datetime.now(timezone.utc)
        if not self.is_configured():
            self._record_run(source_ref, started, "requires_credentials", 0, 0,
                             "credenciais/permissão indisponível")
            raise RequiresCredentials(f"{self.platform.value}: credenciais não configuradas")
        collected = new = 0
        try:
            for item, _ in self.collect(source_ref, cursor):
                collected += 1
                if self._is_new(item):
                    new += 1
                    yield item
            self._record_run(source_ref, started, "ok", collected, new)
            return {"status": "ok", "collected": collected, "new": new}
        except Exception as e:
            self._record_run(source_ref, started, "failed", collected, new, str(e))
            raise
