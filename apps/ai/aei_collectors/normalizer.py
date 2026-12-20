"""Normalização plataforma → SocialContent (spec §4)."""
import hashlib
import json
from datetime import datetime, timezone
from .models import SocialContent, Platform, ContentType, EngagementMetrics

def _parse_dt(value) -> datetime | None:
    if not value:
        return None
    if isinstance(value, datetime):
        return value
    try:
        return datetime.fromisoformat(str(value).replace("Z", "+00:00"))
    except Exception:
        return None

def _hash(platform: Platform, external_id: str, text: str | None) -> str:
    raw = f"{platform.value}:{external_id}:{(text or '')[:500]}"
    return hashlib.sha256(raw.encode()).hexdigest()[:32]

def normalize_facebook(item: dict, source_ref: str | None = None) -> SocialContent:
    mid = item.get("id") or item.get("message_id") or ""
    text = item.get("message") or item.get("text") or item.get("caption")
    return SocialContent(
        platform=Platform.FACEBOOK,
        external_content_id=str(mid),
        external_author_id=str(item.get("from", {}).get("id", "")) or None,
        content_type=ContentType.POST,
        text_content=text,
        published_at=_parse_dt(item.get("created_time")),
        original_url=item.get("permalink_url") or item.get("link"),
        engagement=EngagementMetrics(
            likes=(item.get("reactions") or {}).get("summary", {}).get("total_count") if isinstance(item.get("reactions"), dict) else item.get("likes", {}).get("summary", {}).get("total_count") if isinstance(item.get("likes"), dict) else None,
            comments=(item.get("comments") or {}).get("summary", {}).get("total_count") if isinstance(item.get("comments"), dict) else None,
            shares=(item.get("shares") or {}).get("count") if isinstance(item.get("shares"), dict) else None,
        ),
        source_reference=source_ref,
        content_hash=_hash(Platform.FACEBOOK, str(mid), text),
        raw_payload=item,
    )

def normalize_youtube(item: dict, source_ref: str | None = None) -> SocialContent:
    vid = item.get("id", {})
    vid = vid.get("videoId") if isinstance(vid, dict) else vid
    snip = item.get("snippet", {})
    stats = item.get("statistics", {}) or {}
    def _i(v):
        try: return int(v)
        except Exception: return None
    return SocialContent(
        platform=Platform.YOUTUBE,
        external_content_id=str(vid),
        external_author_id=snip.get("channelId"),
        content_type=ContentType.VIDEO,
        text_content=snip.get("title"),
        description=snip.get("description"),
        published_at=_parse_dt(snip.get("publishedAt")),
        original_url=f"https://www.youtube.com/watch?v={vid}" if vid else None,
        engagement=EngagementMetrics(
            likes=_i(stats.get("likeCount")),
            comments=_i(stats.get("commentCount")),
            views=_i(stats.get("viewCount")),
        ),
        language=snip.get("defaultAudioLanguage") or snip.get("defaultLanguage"),
        source_reference=source_ref,
        content_hash=_hash(Platform.YOUTUBE, str(vid), snip.get("title")),
        raw_payload=item,
    )

def normalize_x(item: dict, source_ref: str | None = None) -> SocialContent:
    mid = item.get("id") or ""
    metrics = item.get("public_metrics", {}) or {}
    return SocialContent(
        platform=Platform.X,
        external_content_id=str(mid),
        external_author_id=str((item.get("author_id") or "")),
        content_type=ContentType.POST,
        text_content=item.get("text"),
        published_at=_parse_dt(item.get("created_at")),
        original_url=f"https://x.com/i/web/status/{mid}" if mid else None,
        engagement=EngagementMetrics(
            likes=metrics.get("like_count"),
            shares=metrics.get("retweet_count"),
            replies=metrics.get("reply_count"),
            views=metrics.get("impression_count"),
        ),
        source_reference=source_ref,
        content_hash=_hash(Platform.X, str(mid), item.get("text")),
        raw_payload=item,
    )

def normalize_tiktok(item: dict, source_ref: str | None = None) -> SocialContent:
    vid = item.get("id") or item.get("aweme_id") or ""
    stats = item.get("statistics", {}) or {}
    desc = item.get("desc") or ""
    return SocialContent(
        platform=Platform.TIKTOK,
        external_content_id=str(vid),
        external_author_id=str((item.get("author", {}) or {}).get("unique_id") or "") or None,
        content_type=ContentType.VIDEO,
        text_content=desc or None,
        description=desc or None,
        published_at=_parse_dt(item.get("create_time") or item.get("createTime")),
        original_url=f"https://www.tiktok.com/@{(item.get('author') or {}).get('unique_id','')}/video/{vid}" if vid else None,
        engagement=EngagementMetrics(
            likes=stats.get("digg_count"),
            shares=stats.get("share_count"),
            comments=stats.get("comment_count"),
            views=stats.get("play_count"),
        ),
        source_reference=source_ref,
        content_hash=_hash(Platform.TIKTOK, str(vid), desc),
        raw_payload=item,
    )
