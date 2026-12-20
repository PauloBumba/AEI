"""TikTokCollector — TikTok Research/Display API.
Acesso muito restrito (parceiros aprovados). Sem token → RequiresCredentials.
Estrutura pronta; endpoint real depende de aprovação TikTok."""
from __future__ import annotations
from typing import Iterator
from ..base import BaseCollector, RequiresCredentials
from ..models import Platform, SocialContent
from ..normalizer import normalize_tiktok
from ..config import settings

class TikTokCollector(BaseCollector):
    platform = Platform.TIKTOK
    API = "https://open.tiktokapis.com/v2"

    def __init__(self, access_token: str | None = None, **kw):
        super().__init__(**kw)
        self.token = access_token or settings.tiktok_access_token

    def is_configured(self) -> bool:
        return bool(self.token)

    def collect(self, source_ref: str, cursor: str | None = None) -> Iterator[tuple[SocialContent, str | None]]:
        if not self.is_configured():
            raise RequiresCredentials("tiktok: defina AEI_TIKTOK_ACCESS_TOKEN (acesso Research API restrito)")
        # Endpoint de pesquisa de vídeos — requer app aprovado TikTok
        r = self._get(f"{self.API}/research/video/query/", params={"fields": "id,video_description,create_time,statistics,author"},
                      headers={"Authorization": f"Bearer {self.token}"})
        data = r.json()
        for item in data.get("data", {}).get("videos", []) or data.get("data", []) or []:
            yield normalize_tiktok(item, source_ref=source_ref), None
