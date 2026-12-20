"""Eventos Kafka do módulo de ingestão (spec §5).
Tópicos: aei.social.raw.v1, aei.social.validated.v1, aei.social.rejected.v1,
aei.social.metrics.updated.v1, aei.social.collection.failed.v1"""
from __future__ import annotations
import json, uuid
from datetime import datetime, timezone
from .models import SocialContent

TOPICS = {
    "raw": "aei.social.raw.v1",
    "validated": "aei.social.validated.v1",
    "rejected": "aei.social.rejected.v1",
    "metrics": "aei.social.metrics.updated.v1",
    "failed": "aei.social.collection.failed.v1",
}

def _envelope(event_type: str, payload: dict, correlation_id: str | None = None) -> dict:
    return {
        "EventId": str(uuid.uuid4()),
        "EventType": event_type,
        "EventVersion": "1.0",
        "OccurredAt": datetime.now(timezone.utc).isoformat(),
        "CorrelationId": correlation_id or str(uuid.uuid4()),
        "CausationId": None,
        "SourceId": payload.get("source_reference"),
        "Payload": payload,
        "ModelVersion": None,
    }

def raw_event(item: SocialContent, correlation_id: str | None = None) -> tuple[str, dict]:
    env = _envelope("SocialContent.Collected.v1", item.model_dump(mode="json"), correlation_id)
    return TOPICS["raw"], env

def validated_event(item: SocialContent, correlation_id: str | None = None) -> tuple[str, dict]:
    env = _envelope("SocialContent.Validated.v1", item.model_dump(mode="json"), correlation_id)
    return TOPICS["validated"], env

def rejected_event(platform: str, external_id: str, reason: str, correlation_id: str | None = None) -> tuple[str, dict]:
    env = _envelope("SocialContent.Rejected.v1",
                    {"platform": platform, "external_id": external_id, "reason": reason}, correlation_id)
    return TOPICS["rejected"], env

def metrics_event(platform: str, source_ref: str, metrics: dict, correlation_id: str | None = None) -> tuple[str, dict]:
    env = _envelope("SocialContent.MetricsUpdated.v1",
                    {"platform": platform, "source_reference": source_ref, "metrics": metrics}, correlation_id)
    return TOPICS["metrics"], env

def failed_event(platform: str, source_ref: str, error: str, correlation_id: str | None = None) -> tuple[str, dict]:
    env = _envelope("SocialContent.CollectionFailed.v1",
                    {"platform": platform, "source_reference": source_ref, "error": error}, correlation_id)
    return TOPICS["failed"], env
