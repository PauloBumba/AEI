"""YouTubeCollector — YouTube Data API v3 (search.list + videos.list).
Requer API key do Google Cloud. Sem key → RequiresCredentials."""
from __future__ import annotations
from typing import Iterator
from ..base import BaseCollector, RequiresCredentials
from ..models import Platform, SocialContent
from ..normalizer import normalize_youtube
from ..config import settings

class YouTubeCollector(BaseCollector):
    platform = Platform.YOUTUBE
    API = "https://www.googleapis.com/youtube/v3"

    def __init__(self, api_key: str | None = None, **kw):
        super().__init__(**kw)
        self.key = api_key or settings.youtube_api_key

    def is_configured(self) -> bool:
        return bool(self.key)

    def collect(self, source_ref: str, cursor: str | None = None) -> Iterator[tuple[SocialContent, str | None]]:
        if not self.is_configured():
            raise RequiresCredentials("youtube: defina AEI_YOUTUBE_API_KEY")
        # source_ref = channel_id → videos recentes do canal
        r = self._get(f"{self.API}/search", params={
            "key": self.key, "channelId": source_ref, "part": "snippet",
            "order": "date", "maxResults": settings.page_size,
            "type": "video", "pageToken": cursor or ""})
        data = r.json()
        ids = [i["id"]["videoId"] for i in data.get("items", []) if i.get("id", {}).get("videoId")]
        if ids:
            stats = self._get(f"{self.API}/videos", params={
                "key": self.key, "id": ",".join(ids),
                "part": "snippet,statistics"}).json()
            for item in stats.get("items", []):
                yield normalize_youtube(item, source_ref=source_ref), None
        nxt = data.get("nextPageToken")
        if nxt:
            yield from self.collect(source_ref, cursor=nxt)
