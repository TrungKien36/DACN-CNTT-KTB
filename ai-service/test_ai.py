from fastapi.testclient import TestClient
from main import app, mock_evaluation


def test_mock_is_labeled_and_never_invents_pronunciation():
    result = mock_evaluation("I is learning English every day.", True)
    assert result.mode == "mock"
    assert result.scores.pronunciation is None
    assert result.scores.fluency is None
    assert result.estimatedBand is None
    assert "I am" in result.rewrite
    assert result.transcript == "I is learning English every day."


def test_service_requires_secret(monkeypatch):
    monkeypatch.setenv("AI_SERVICE_KEY", "test-secret")
    client = TestClient(app)
    assert client.post("/writing", json={"text": "This is my English essay."}).status_code == 403


def test_mock_endpoint_and_input_limits(monkeypatch):
    monkeypatch.setenv("AI_SERVICE_KEY", "test-secret")
    monkeypatch.delenv("LLM_API_KEY", raising=False)
    client = TestClient(app)
    headers = {"x-service-key": "test-secret"}
    result = client.post("/writing", json={"text": "This is my English essay."}, headers=headers)
    assert result.status_code == 200
    assert result.json()["mode"] == "mock"
    assert client.post("/writing", json={"text": "short"}, headers=headers).status_code == 422


def test_no_stt_key_never_fabricates_transcript(monkeypatch):
    monkeypatch.setenv("AI_SERVICE_KEY", "test-secret")
    monkeypatch.delenv("OPENAI_API_KEY", raising=False)
    client = TestClient(app)
    result = client.post("/speaking/audio", files={"audio": ("recording.webm", b"test", "audio/webm")}, headers={"x-service-key": "test-secret"})
    assert result.status_code == 503
