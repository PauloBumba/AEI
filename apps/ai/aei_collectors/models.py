"""Modelo normalizado SocialContent — independente da plataforma (spec §4)."""
from __future__ import annotations
from datetime import datetime
from enum import Enum
from typing import Any
from pydantic import BaseModel, Field

class Platform(str, Enum):
    FACEBOOK = "facebook"
    TIKTOK = "tiktok"
    YOUTUBE = "youtube"
    X = "x"
    NEWS = "news"
    WEB = "web"

class ContentType(str, Enum):
    POST = "post"
    VIDEO = "video"
    COMMENT = "comment"
    REPLY = "reply"
    ARTICLE = "article"
    UNKNOWN = "unknown"

class TriState(int):
    """Distingue indisponível / não coletado / zero (spec §2)."""
    UNAVAILABLE = -1
    NOT_COLLECTED = -2
    ZERO = 0

class EngagementMetrics(BaseModel):
    likes: int | None = None
    shares: int | None = None
    comments: int | None = None
    views: int | None = None
    replies: int | None = None

class SocialContent(BaseModel):
    platform: Platform
    external_content_id: str
    external_author_id: str | None = None
    content_type: ContentType = ContentType.UNKNOWN
    text_content: str | None = None
    description: str | None = None
    published_at: datetime | None = None
    collected_at: datetime = Field(default_factory=datetime.utcnow)
    original_url: str | None = None
    engagement: EngagementMetrics = Field(default_factory=EngagementMetrics)
    language: str | None = None
    source_reference: str | None = None       # página/canal/perfil monitorizado
    raw_payload_reference: str | None = None  # URL/ID do payload bruto guardado
    content_hash: str                         # dedup
    raw_payload: dict[str, Any] | None = None # payload original quando permitido
