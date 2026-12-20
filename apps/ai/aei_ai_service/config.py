from pydantic_settings import BaseSettings

class Settings(BaseSettings):
    app_name: str = "aei-ai-service"
    environment: str = "development"
    log_level: str = "info"
    rabbitmq_url: str = "amqp://aei:aei_dev_password@localhost:5672/"
    kafka_bootstrap: str = "localhost:9092"
    ollama_host: str = "http://localhost:11434"

    model_config = {"env_prefix": "AEI_"}

settings = Settings()
