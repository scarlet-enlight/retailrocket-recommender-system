# ML Recommendation Service

Internal Python microservice responsible for mining Apriori market-basket association rules from Retailrocket shopping baskets, exporting them to PostgreSQL (`ml.recommendation_rules`), and serving low-latency product recommendations via FastAPI to the ASP.NET Core backend.

---

## Directory Structure

```text
ml-service/
├── Dockerfile              # Non-root Python 3.12 container image with /health check
├── requirements.txt        # Python dependencies
├── notebooks/
│   ├── 01_eda.ipynb                  # Exploratory data analysis of Retailrocket events
│   ├── 02_apriori_experiments.ipynb  # Basket definition & Apriori hyperparameter tuning
│   └── 03_model_evaluation.ipynb     # Offline ranking evaluation & visualizations
├── src/
│   ├── config.py           # Paths, Apriori thresholds, DB & FastAPI configuration
│   ├── pipeline.py         # Basket loading (Parquet + CSV fallback) & Apriori mining
│   ├── train.py            # End-to-end training & CSV / PostgreSQL export
│   ├── evaluate.py         # Offline Hit Rate@K, Precision@K, Recall@K vs. popularity
│   └── main.py             # FastAPI application & in-memory rule cache
└── tests/
    └── test_service.py     # Unit tests for API endpoints, auth, basket loader & Docker config
```

---

## Data & Database Prerequisites

1. **Input baskets:**
   - Primary source: `data/processed/baskets.parquet` (produced by `data-pipeline`, containing `basket_type`, `basket_id`, and `item_id`).
   - Fallback source: if `baskets.parquet` is missing, `src/pipeline.py` emits a `UserWarning` and builds baskets directly from `data/raw/events.csv`.
2. **Database export prerequisite:**
   - Exporting rules to `ml.recommendation_rules` requires `historical.items` to be populated first by `data-pipeline` (for foreign-key integrity).
   - If `historical.items` is empty or PostgreSQL is unreachable, training safely saves rules to `data/processed/recommendation_rules.csv` and skips the database write.
   - Schema is defined in `database/init.sql` (`snake_case`), with compatibility preserved for EF Core (`PascalCase`) column names.

---

## Default Apriori Hyperparameters

Configured in `src/config.py` (selected in `notebooks/02_apriori_experiments.ipynb`):

| Parameter | Default | Description |
| :--- | :--- | :--- |
| `BASKET_TYPE` | `session_cart` | Supported values: `session_cart`, `transaction` |
| `MIN_SUPPORT` | `0.0005` | Minimum itemset support (0.05% of multi-item baskets) |
| `MIN_CONFIDENCE` | `0.10` | Minimum conditional probability `P(B given A)` (10%) |
| `MIN_LIFT` | `1.20` | Minimum positive correlation threshold |

Only multi-item baskets (>= 2 distinct items) and 1-to-1 pairwise rules (`if_item_id -> then_item_id`) are generated.

---

## Environment Variables

`src/config.py` automatically loads `.env` from the repository root (created from `.env.example`) if it exists.

| Variable | Default (Local) | Default (Docker Compose) | Description |
| :--- | :--- | :--- | :--- |
| `DB_HOST` | `localhost` | `postgres` | PostgreSQL hostname |
| `DB_PORT` | `DB_HOST_PORT` or `5559` | `5432` | PostgreSQL port |
| `DB_NAME` | `retailrocket` | `${DB_NAME}` | Database name |
| `DB_USER` | `admin` | `${DB_USER}` | Database user |
| `DB_PASSWORD` | *(empty)* | `${DB_PASSWORD}` | Database password |
| `ML_HOST` | `127.0.0.1` | `0.0.0.0` | FastAPI bind host |
| `ML_PORT` | `8000` | `8000` | FastAPI listen port |
| `ML_ALLOWED_ORIGINS` | `http://localhost:7228,https://localhost:6086,http://backend:8080` | same | Comma-separated CORS allow-list |
| `ML_API_KEY` | *(empty)* | `${ML_API_KEY:-}` | Internal API key for `POST /train` (fail-closed when empty) |

---

## Running with Docker Compose

From the repository root:

```bash
cp .env.example .env
docker compose up -d --build
```

`retailrocket-ml-service` starts automatically once PostgreSQL passes its health check. For security, port `8000` is only exposed internally inside the Docker network (`http://ml-service:8000`) for the ASP.NET Core backend and is not published to the host.

Once `data-pipeline` has populated `historical.items` and `data/processed/baskets.parquet`, you can run training directly inside the container (without installing `ml-service/requirements.txt` on the host) and restart the service so it reloads the in-memory rule cache:

```bash
docker exec retailrocket-ml-service python src/train.py
docker compose restart ml-service
```

Alternatively, sending `POST /train` with a valid `X-API-Key` header inside the Docker network trains the model, exports rules, and refreshes the in-memory cache automatically without restarting the container.

---

## Local Development

Install dependencies (Python 3.12 recommended):

```bash
python -m venv .venv
# Linux / macOS: source .venv/bin/activate
# Windows (PowerShell): .venv\Scripts\Activate.ps1
pip install -r ml-service/requirements.txt
```

### 1. Train & Export Rules

```bash
python ml-service/src/train.py
```

Generates `data/processed/recommendation_rules.csv` and writes valid rules to `ml.recommendation_rules` in PostgreSQL (if available and `historical.items` is populated). If the `retailrocket-ml-service` Docker container is already running, restart it (`docker compose restart ml-service`) so its in-memory rule cache reloads the new rules. After training, run `uv run python -m data_pipeline.seed_shop` in `data-pipeline/` to seed `shop.products` for all recommended items.

### 2. Evaluate Model Offline

```bash
python ml-service/src/evaluate.py
```

Runs an 80/20 basket split (`seed=42`) using a given-one protocol at `K = 1, 3, 5, 10`, compares Apriori and Apriori + Popularity (Hybrid) against a Popularity Baseline, and saves results to `data/processed/evaluation_metrics.csv`.

### 3. Start the FastAPI Server Locally

```bash
python ml-service/src/main.py
```

By default, the service listens on `http://127.0.0.1:8000` (interactive OpenAPI docs at `http://127.0.0.1:8000/docs`). On startup, it loads rules into memory from PostgreSQL (`ml.recommendation_rules`), falling back to `data/processed/recommendation_rules.csv` if PostgreSQL is unavailable or empty.

---

## Tests and CI

Unit tests in `ml-service/tests/test_service.py` are self-contained: if `data/processed/recommendation_rules.csv` is not present locally (such as in CI), the test suite automatically creates a temporary synthetic CSV fixture.

Run the same checks executed by GitHub Actions (`.github/workflows/ci.yml`):

```bash
ruff check --select E4,E7,E9,F,I --ignore E402 ml-service/src ml-service/tests
python -m compileall -q ml-service/src ml-service/tests
python -m unittest discover -s ml-service/tests -v
docker build -t retailrocket-ml-service ./ml-service
```

---

## REST API Reference

| Method | Endpoint | Query / Headers | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | — | Returns service status, active rule source (`postgresql`, `local_csv`, or `empty`), and loaded rule count. |
| `GET` | `/rules` | `limit` (1–500, default `20`) | Returns top association rules across the catalog sorted by `lift` and `confidence` descending. |
| `GET` | `/recommendations/{item_id}` | `top_k` (1–50, default `5`) | Returns recommended items (`then_item_id`) for a viewed/trigger item (`if_item_id`). |
| `GET` | `/recommendations/required-item/{item_id}` | `top_k` (1–50, default `5`) | Alias for `/recommendations/{item_id}`. |
| `GET` | `/recommendations/result-item/{item_id}` | `top_k` (1–50, default `5`) | Reverse lookup: returns rules targeting the given `then_item_id`. |
| `POST` | `/train` | Header `X-API-Key: <ML_API_KEY>` | Triggers full Apriori retraining, exports to CSV and PostgreSQL, and refreshes the in-memory cache. Returns `403` if `ML_API_KEY` is unset (fail-closed) or `401` if invalid. |
