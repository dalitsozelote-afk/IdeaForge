# IdeaForge AI service

The FastAPI service generates the invention plan through OpenAI's official Python SDK and Responses API. OpenAI output is schema-validated before it is returned. The legacy individual routes remain available as clearly labelled rule-based compatibility endpoints; the Razor Pages workflow uses `POST /develop`.

## Setup

From the repository root, copy `.env.example` to `.env` and set `OPENAI_API_KEY` locally. Keep `.env` private; it is ignored by Git. The model defaults to `gpt-4.1-mini` and can be changed with `IDEAFORGE_OPENAI_MODEL`.

```powershell
cd ai_service
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe -m uvicorn main:app --host 127.0.0.1 --port 8000
```

Set `IDEAFORGE_OPENAI_TIMEOUT_SECONDS` to a value from 1 through 180 to adjust the request timeout. If no key is configured in OpenAI mode, `/develop` returns HTTP 503; it does not pretend the model ran. To deliberately use the legacy deterministic fallback instead, set `IDEAFORGE_AI_MODE=fallback`. Fallback results identify themselves and do not include supplier prices.

## Pricing limitations

The current permitted catalogue integration is Aroha Irrigation's publicly accessible pump listing. Items are priced only when pump specifications match a catalogue product; all other items are marked unavailable. No exchange-rate conversion, labour price, or transport price is fabricated, so the complete project budget remains unavailable until those costs can be verified.

AI-generated diagrams and build guidance are conceptual only, not certified engineering plans. Review safety, quantities, specifications, supplier availability, and local regulations before construction or purchase.
