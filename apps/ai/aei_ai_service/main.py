import logging
from fastapi import FastAPI
from .config import settings

logging.basicConfig(level=getattr(logging, settings.log_level.upper()))
app = FastAPI(title="AEI AI Service", version="0.1.0")

@app.get("/health")
def health():
    return {"status": "ok", "service": settings.app_name, "env": settings.environment}

@app.get("/api/status")
def status():
    return {"service": "aei-ai-service", "version": "0.1.0", "status": "ok"}

@app.post("/api/ai/process")
def process(payload: dict):
    """Endpoint demonstrativo de processamento — placeholder para NLP/ML."""
    text = payload.get("text", "")
    return {
        "received": len(text),
        "model_version": "demo-0.1.0",
        "result": {"entities": [], "sentiment": None, "note": "pipeline de IA entra nas entregas seguintes"}
    }
