"""FacebookCollector — Graph API oficial (páginas públicas).
Requer Meta app + access token + aprovação (B6). Sem credenciais → RequiresCredentials."""
from __future__ import annotations
from typing import Iterator
from ..base import BaseCollector, RequiresCredentials
from ..models import Platform, SocialContent
from ..normalizer import normalize_facebook
from ..config import settings

class FacebookCollector(BaseCollector):
    platform = Platform.FACEBOOK

    def __init__(self, access_token: str | None = None, **kw):
        super().__init__(**kw)
        self.token = access_token or settings.facebook_access_token
        self.api = f"https://graph.facebook.com/{settings.facebook_api_version}"

    def is_configured(self) -> bool:
        return bool(self.token)

    def collect(self, source_ref: str, cursor: str | None = None) -> Iterator[tuple[SocialContent, str | None]]:
        if not self.is_configured():
            raise RequiresCredentials("facebook: defina AEI_FACEBOOK_ACCESS_TOKEN")
        # source_ref = page_id ou "page_id/posts"
        url = f"{self.api}/{source_ref}/posts"
        params = {"access_token": self.token, "limit": settings.page_size,
                  "fields": "id,message,created_time,permalink_url,reactions.summary(total_count),comments.summary(total_count),shares"}
        if cursor:
            params["after"] = cursor
        r = self._get(url, params=params)
        data = r.json()
        for item in data.get("data", []):
            yield normalize_facebook(item, source_ref=source_ref), None
        paging = (data.get("paging") or {}).get("cursors") or {}
        # cursor real de paginação exposto via paging.next — simplificado
        yield from ()
        self._next_cursor = paging.get("after")
