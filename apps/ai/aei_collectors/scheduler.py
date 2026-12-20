"""Agendador de coleta contínua (spec §6).
Distribui trabalho por fonte; nunca corre coleta pesada dentro da API HTTP."""
from __future__ import annotations
import logging, time, uuid
from typing import Callable
from .base import BaseCollector, RequiresCredentials, CollectionError
from .catalog import MonitorCatalog, MonitorTarget
from .kafka_producer import AeiKafkaProducer
from .kafka_events import raw_event, failed_event

logger = logging.getLogger("aei.scheduler")

class CollectionScheduler:
    def __init__(self, catalog: MonitorCatalog, collectors: dict[str, BaseCollector],
                 producer: AeiKafkaProducer | None = None):
        self.catalog = catalog
        self.collectors = collectors          # platform -> collector instance
        self.producer = producer
        self._running = False

    def run_once(self, platform_filter=None) -> dict:
        """Executa uma ronda de coleta para todos os alvos ativos."""
        results = {"ok": 0, "failed": 0, "skipped": 0, "details": []}
        for target in self.catalog.list(platform=platform_filter):
            collector = self.collectors.get(target.platform.value)
            if not collector:
                results["skipped"] += 1
                continue
            corr = str(uuid.uuid4())
            try:
                count = 0
                for item in collector.run(target.reference):
                    count += 1
                    if self.producer:
                        topic, env = raw_event(item, correlation_id=corr)
                        self.producer.send(topic, env, key=f"{target.platform.value}:{item.external_content_id}")
                results["ok"] += 1
                results["details"].append({"source": target.reference, "items": count, "status": "ok"})
            except RequiresCredentials as e:
                results["skipped"] += 1
                results["details"].append({"source": target.reference, "status": "requires_credentials"})
                logger.warning("collector %s needs credentials", target.platform.value)
            except Exception as e:
                results["failed"] += 1
                results["details"].append({"source": target.reference, "status": "failed", "error": str(e)})
                if self.producer:
                    topic, env = failed_event(target.platform.value, target.reference, str(e), corr)
                    self.producer.send(topic, env)
        return results

    def run_forever(self, interval_seconds: int = 3600, platform_filter=None):
        """Loop de coleta contínua — corre como worker separado, nunca na API."""
        self._running = True
        while self._running:
            try:
                res = self.run_once(platform_filter)
                logger.info("collection round: %s", res)
            except Exception as e:
                logger.error("scheduler round failed: %s", e)
            time.sleep(interval_seconds)

    def stop(self):
        self._running = False
