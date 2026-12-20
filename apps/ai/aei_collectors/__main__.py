"""CLI: python -m aei_collectors run-once|run-forever|list"""
import sys, logging
from .catalog import MonitorCatalog, MonitorTarget
from .collectors import ALL_COLLECTORS
from .scheduler import CollectionScheduler
from .kafka_producer import AeiKafkaProducer
from .config import settings

logging.basicConfig(level=logging.INFO)

def main():
    cmd = sys.argv[1] if len(sys.argv) > 1 else "run-once"
    db = settings.state_db_path
    catalog = MonitorCatalog(db)
    collectors = {c.platform.value: c(state_db=db) for c in ALL_COLLECTORS}
    producer = AeiKafkaProducer()
    sched = CollectionScheduler(catalog, collectors, producer)
    if cmd == "run-once":
        print(sched.run_once())
    elif cmd == "run-forever":
        sched.run_forever(interval_seconds=int(sys.argv[2]) if len(sys.argv) > 2 else 3600)
    elif cmd == "list":
        for t in catalog.list(active_only=False):
            print(t)

if __name__ == "__main__":
    main()
