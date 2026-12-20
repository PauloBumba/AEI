import pytest
from datetime import datetime, timezone
from aei_collectors.models import Platform, SocialContent, ContentType, EngagementMetrics
from aei_collectors.normalizer import normalize_youtube, normalize_x, normalize_facebook, normalize_tiktok
from aei_collectors.base import BaseCollector, RequiresCredentials
from aei_collectors.collectors import FacebookCollector, YouTubeCollector, XCollector, TikTokCollector
from aei_collectors.kafka_events import raw_event, failed_event, TOPICS
from aei_collectors.catalog import MonitorCatalog, MonitorTarget
import tempfile, os

@pytest.fixture
def db():
    f = tempfile.NamedTemporaryFile(suffix=".db", delete=False)
    f.close()
    yield f.name
    os.unlink(f.name)

def test_normalize_youtube():
    item = {"id": {"videoId": "abc123"}, "snippet": {"title": "Debate", "channelId": "ch1",
            "publishedAt": "2026-01-01T10:00:00Z", "description": "desc"},
            "statistics": {"likeCount": "10", "commentCount": "3", "viewCount": "100"}}
    c = normalize_youtube(item, source_ref="ch1")
    assert c.platform == Platform.YOUTUBE and c.external_content_id == "abc123"
    assert c.engagement.likes == 10 and c.engagement.views == 100
    assert c.content_hash

def test_normalize_x():
    item = {"id": "99", "text": "campanha", "author_id": "u1",
            "created_at": "2026-01-01T10:00:00Z",
            "public_metrics": {"like_count": 5, "retweet_count": 2, "reply_count": 1, "impression_count": 50}}
    c = normalize_x(item)
    assert c.platform == Platform.X and c.engagement.likes == 5

def test_normalize_facebook():
    item = {"id": "p1", "message": "post", "created_time": "2026-01-01T10:00:00Z",
            "permalink_url": "https://fb.com/p1",
            "comments": {"summary": {"total_count": 4}}}
    c = normalize_facebook(item)
    assert c.platform == Platform.FACEBOOK and c.engagement.comments == 4

def test_normalize_tiktok():
    item = {"id": "v1", "desc": "video", "create_time": 1767225600,
            "author": {"unique_id": "user1"}, "statistics": {"digg_count": 7, "play_count": 200}}
    c = normalize_tiktok(item)
    assert c.platform == Platform.TIKTOK and c.engagement.likes == 7

def test_collectors_require_credentials(db):
    cases = [
        (FacebookCollector, {"access_token": ""}),
        (YouTubeCollector, {"api_key": ""}),
        (XCollector, {"bearer_token": ""}),
        (TikTokCollector, {"access_token": ""}),
    ]
    for cls, kw in cases:
        c = cls(state_db=db, **kw)
        assert not c.is_configured()
        with pytest.raises(RequiresCredentials):
            list(c.run("test-source"))

def test_dedup(db):
    c = YouTubeCollector(api_key="fake", state_db=db)
    item = SocialContent(platform=Platform.YOUTUBE, external_content_id="v1",
                         text_content="t", content_hash="h1")
    assert c._is_new(item) is True
    assert c._is_new(item) is False  # duplicado

def test_kafka_events():
    item = SocialContent(platform=Platform.X, external_content_id="1", content_hash="h")
    topic, env = raw_event(item)
    assert topic == TOPICS["raw"]
    assert env["EventType"] == "SocialContent.Collected.v1"
    assert env["EventId"] and env["CorrelationId"] and env["EventVersion"] == "1.0"
    t2, e2 = failed_event("x", "src", "boom")
    assert t2 == TOPICS["failed"] and e2["Payload"]["error"] == "boom"

def test_catalog(db):
    cat = MonitorCatalog(db)
    tid = cat.add(MonitorTarget(platform=Platform.FACEBOOK, kind="page",
                                reference="page123", candidate_ref="candidato-x"))
    targets = cat.list(platform=Platform.FACEBOOK)
    assert len(targets) == 1 and targets[0].reference == "page123"
