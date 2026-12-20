"""Configuração dos coletores — credenciais via env, nunca no código."""
from pydantic_settings import BaseSettings

class CollectorSettings(BaseSettings):
    # Brokers
    kafka_bootstrap: str = "localhost:9092"
    # Credenciais por plataforma (vazio = conector reporta 'requires_credentials')
    facebook_access_token: str = ""
    facebook_api_version: str = "v21.0"
    tiktok_access_token: str = ""
    youtube_api_key: str = ""
    x_bearer_token: str = ""
    # Limites
    default_rate_limit_per_min: int = 60
    max_retries: int = 3
    page_size: int = 50
    # Estado local dos coletores
    state_db_path: str = "collector_state.db"

    model_config = {"env_prefix": "AEI_"}

settings = CollectorSettings()
