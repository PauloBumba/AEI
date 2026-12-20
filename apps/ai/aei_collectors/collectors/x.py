"""XCollector — X API v2 (recent search / user timelines).
Requer Bearer Token (plano pago para volume útil). Sem token → RequiresCredentials."""
from __future__ import annotations
from typing import Iterator
from ..base import BaseCollector, RequiresCredentials
from ..models import Platform, SocialContent
from ..normalizer import normalize_x
from ..config import settings

class XCollector(BaseCollector):
    platform = Platform.X
    API = "https://api.twitter.com/2"

    def __init__(self, bearer_token: str | None = None, **kw):
        super().__init__(**kw)
        self.token = bearer_token or settings.x_bearer_token

    def is_configured(self) -> bool:
        return bool(self.token)

    def collect(self, source_ref: str, cursor: str | None = None) -> Iterator[tuple[SocialContent, str | None]]:
        if not self.is_configured():
            raise RequiresCredentials("x: defina AEI_X_BEARER_TOKEN")
        # source_ref = query de pesquisa recente (ex.: "eleições Angola") ou @user
        params = {"max_results": min(settings.page_size, 100),
                  "tweet.fields": "created_at,public_metrics,author_id,text",
                  "expansions": "author_id"}
        if source_ref.startswith("@"):
            url = f"{self.API}/users/by/username/{source_ref[1:]}/tweets"
        else:
            url = f"{self.API}/tweets/search/recent"
            params["query"] = source_ref
        if cursor:
            params["pagination_token"] = cursor
        r = self._get(url, params=params, headers={"Authorization": f"Bearer {self.token}"})
        data = r.json()
        for t in data.get("data", []):
            yield normalize_x(t, source_ref=source_ref), None
        meta = data.get("meta", {})
        if meta.get("next_token"):
            yield from self.collect(source_ref, cursor=meta["next_token"])
