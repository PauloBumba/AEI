from fastapi.testclient import TestClient
from aei_ai_service.main import app

client = TestClient(app)

def test_health():
    r = client.get("/health")
    assert r.status_code == 200
    assert r.json()["status"] == "ok"

def test_status():
    r = client.get("/api/status")
    assert r.status_code == 200
    assert r.json()["service"] == "aei-ai-service"

def test_process():
    r = client.post("/api/ai/process", json={"text": "teste"})
    assert r.status_code == 200
    assert r.json()["received"] == 5
