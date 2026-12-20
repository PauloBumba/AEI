"""Produtor Kafka para eventos de ingestão — kafka-python (sem dependência de broker extra)."""
from __future__ import annotations
import json, logging
from kafka import KafkaProducer
from .config import settings

logger = logging.getLogger("aei.kafka")

class AeiKafkaProducer:
    def __init__(self, bootstrap: str | None = None):
        self._producer = KafkaProducer(
            bootstrap_servers=bootstrap or settings.kafka_bootstrap,
            value_serializer=lambda v: json.dumps(v).encode("utf-8"),
            key_serializer=lambda k: k.encode("utf-8") if k else None,
        )

    def send(self, topic: str, event: dict, key: str | None = None):
        try:
            self._producer.send(topic, value=event, key=key)
            self._producer.flush(timeout=10)
            logger.info("kafka sent %s event=%s", topic, event.get("EventType"))
        except Exception as e:
            logger.error("kafka send failed %s: %s", topic, e)
            raise

    def close(self):
        self._producer.close()
