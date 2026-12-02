"""
Automated tests for the ML recommendation service configuration,
FastAPI endpoints, and Docker deployment settings.
"""

import sys
import tempfile
import unittest
import uuid
import warnings
from pathlib import Path
from unittest.mock import patch

import pandas as pd
from fastapi import HTTPException

# Add ml-service root to sys.path
ML_SERVICE_ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ML_SERVICE_ROOT))

import src.main as main_module
from src.pipeline import load_baskets


def _extract_compose_service_block(compose_text: str, service_name: str) -> str:
    """Return the YAML block for a single service under top-level `services:`."""
    in_services = False
    service_indent: int | None = None
    collecting = False
    collected: list[str] = []

    for line in compose_text.splitlines():
        stripped = line.strip()
        if not stripped or stripped.startswith("#"):
            if collecting:
                collected.append(line)
            continue

        indent = len(line) - len(line.lstrip(" "))
        uncommented = line.split("#", 1)[0].strip()

        if not in_services:
            if indent == 0 and uncommented == "services:":
                in_services = True
            continue

        if indent == 0:
            break

        if service_indent is None:
            service_indent = indent

        if collecting:
            if indent <= service_indent:
                break
            collected.append(line)
        elif indent == service_indent and uncommented == f"{service_name}:":
            collecting = True
            collected.append(line)

    if not collected:
        raise AssertionError(
            f"Service '{service_name}' not found under 'services:' in docker-compose.yml"
        )

    return "\n".join(collected)


class TestMLServiceAndDockerConfig(unittest.TestCase):
    """Verify FastAPI endpoints, API key protection, and Docker configuration."""

    @classmethod
    def setUpClass(cls) -> None:
        cls._tmp_dir = None
        cls._original_csv_path = main_module.LOCAL_RULES_CSV_PATH

        # Provide synthetic rules when running in CI without local data/processed/ CSV
        if not main_module.LOCAL_RULES_CSV_PATH.exists():
            cls._tmp_dir = tempfile.TemporaryDirectory()
            fixture_csv = Path(cls._tmp_dir.name) / "recommendation_rules.csv"
            pd.DataFrame(
                {
                    "if_item_id": [101, 102, 103, 104, 105],
                    "then_item_id": [201, 202, 203, 204, 205],
                    "support": [0.002, 0.0018, 0.0015, 0.0012, 0.001],
                    "confidence": [0.45, 0.40, 0.35, 0.30, 0.25],
                    "lift": [5.2, 4.8, 4.1, 3.5, 2.9],
                }
            ).to_csv(fixture_csv, index=False)
            main_module.LOCAL_RULES_CSV_PATH = fixture_csv

        main_module.refresh_rules_cache()

    @classmethod
    def tearDownClass(cls) -> None:
        main_module.LOCAL_RULES_CSV_PATH = cls._original_csv_path
        if cls._tmp_dir is not None:
            cls._tmp_dir.cleanup()

    def test_health_endpoint(self) -> None:
        response = main_module.health_check()
        self.assertEqual(response.status, "ok")
        self.assertIn(response.source, ("postgresql", "local_csv"))
        self.assertGreater(response.rules_count, 0)

    def test_get_top_rules_returns_valid_uuid_rule_ids(self) -> None:
        rules = main_module.get_top_rules(limit=5)
        self.assertEqual(len(rules), 5)
        for rule in rules:
            parsed_uuid = uuid.UUID(str(rule["rule_id"]))
            self.assertEqual(str(parsed_uuid), rule["rule_id"])
            self.assertGreater(rule["lift"], 1.0)

    def test_required_item_and_result_item_recommendations(self) -> None:
        sample_rule = main_module.get_top_rules(limit=1)[0]
        if_id = int(sample_rule["if_item_id"])
        then_id = int(sample_rule["then_item_id"])

        req_res = main_module.get_recommendations_for_item(item_id=if_id, top_k=5)
        self.assertEqual(req_res.item_id, if_id)
        self.assertGreaterEqual(req_res.count, 1)
        self.assertTrue(any(r.then_item_id == then_id for r in req_res.recommendations))

        res_target = main_module.get_recommendations_by_result_item(
            item_id=then_id, top_k=5
        )
        self.assertEqual(res_target.item_id, then_id)
        self.assertGreaterEqual(res_target.count, 1)
        self.assertTrue(any(r.if_item_id == if_id for r in res_target.recommendations))

    def test_train_endpoint_fail_closed_without_api_key(self) -> None:
        with patch.object(main_module, "ML_API_KEY", ""):
            with self.assertRaises(HTTPException) as ctx:
                main_module.verify_internal_api_key(x_api_key="any-key")
            self.assertEqual(ctx.exception.status_code, 403)

    def test_train_endpoint_rejects_invalid_api_key(self) -> None:
        with patch.object(main_module, "ML_API_KEY", "secret-test-key"):
            with self.assertRaises(HTTPException) as ctx:
                main_module.verify_internal_api_key(x_api_key="wrong-key")
            self.assertEqual(ctx.exception.status_code, 401)

            # Matching key succeeds without raising
            main_module.verify_internal_api_key(x_api_key="secret-test-key")

    def test_dockerfile_and_compose_security_constraints(self) -> None:
        dockerfile_path = ML_SERVICE_ROOT / "Dockerfile"
        compose_path = ML_SERVICE_ROOT.parent / "docker-compose.yml"

        self.assertTrue(dockerfile_path.exists(), "ml-service/Dockerfile must exist")
        dockerfile_text = dockerfile_path.read_text(encoding="utf-8")
        self.assertIn("ML_HOST=0.0.0.0", dockerfile_text)
        self.assertIn("EXPOSE 8000", dockerfile_text)
        self.assertIn("HEALTHCHECK", dockerfile_text)

        compose_text = compose_path.read_text(encoding="utf-8")
        self.assertIn("pg_isready", compose_text)

        ml_section = _extract_compose_service_block(compose_text, "ml-service")
        self.assertIn("ML_HOST: 0.0.0.0", ml_section)
        self.assertIn('expose:\n      - "8000"', ml_section)
        self.assertIn("./data:/app/data", ml_section)
        self.assertIn("condition: service_healthy", ml_section)

        # Ensure ml-service does not publish host ports
        has_ports = any(
            line.strip().startswith("ports:") for line in ml_section.splitlines()
        )
        self.assertFalse(has_ports, "ml-service must not publish host ports")

    def test_compose_service_block_isolates_ml_service_ports(self) -> None:
        sample_compose = (
            "name: retailrocket\n"
            "services:\n"
            "  backend:\n"
            "    ports:\n"
            '      - "7228:7228"\n'
            "    depends_on:\n"
            "      ml-service:\n"
            "        condition: service_started\n"
            "  ml-service:\n"
            "    expose:\n"
            '      - "8000"\n'
            "  frontend:\n"
            "    ports:\n"
            '      - "3000:80"\n'
            "volumes:\n"
            "  pgdata:\n"
        )
        ml_section = _extract_compose_service_block(sample_compose, "ml-service")
        self.assertIn('expose:\n      - "8000"', ml_section)
        self.assertNotIn("ports:", ml_section)
        self.assertNotIn("frontend:", ml_section)

        bad_compose = (
            "services:\n"
            "  ml-service:\n"
            "    ports:\n"
            '      - "8000:8000"\n'
            "  frontend:\n"
            "    ports:\n"
            '      - "3000:80"\n'
        )
        bad_section = _extract_compose_service_block(bad_compose, "ml-service")
        self.assertTrue(
            any(line.strip().startswith("ports:") for line in bad_section.splitlines())
        )

    def test_load_baskets_rejects_unknown_or_missing_basket_type(self) -> None:
        with self.assertRaises(ValueError) as ctx:
            load_baskets(basket_type="invalid_type")
        self.assertIn("Unknown basket_type", str(ctx.exception))

        with tempfile.TemporaryDirectory() as tmp_dir:
            parquet_path = Path(tmp_dir) / "baskets.parquet"
            df = pd.DataFrame(
                {
                    "basket_type": ["session_cart", "session_cart"],
                    "basket_id": ["v1_2020-01-01", "v1_2020-01-01"],
                    "item_id": [101, 102],
                }
            )
            df.to_parquet(parquet_path, index=False)

            with self.assertRaises(ValueError) as missing_ctx:
                load_baskets(processed_path=parquet_path, basket_type="transaction")
            self.assertIn(
                "Requested basket_type 'transaction' not found",
                str(missing_ctx.exception),
            )

        with patch.object(
            main_module,
            "load_baskets",
            side_effect=ValueError("Unknown basket_type 'bad'"),
        ):
            with self.assertRaises(HTTPException) as train_ctx:
                main_module.trigger_retraining()
            self.assertEqual(train_ctx.exception.status_code, 422)
            self.assertIn("Unknown basket_type", str(train_ctx.exception.detail))

    def test_load_baskets_reads_baskets_parquet_and_warns_on_csv_fallback(self) -> None:
        with tempfile.TemporaryDirectory() as tmp_dir:
            tmp_path = Path(tmp_dir)
            parquet_path = tmp_path / "baskets.parquet"
            alias_path = tmp_path / "basket.parquet"
            raw_csv_path = tmp_path / "events.csv"

            df_parquet = pd.DataFrame(
                {
                    "basket_type": ["session_cart", "session_cart", "session_cart"],
                    "basket_id": ["b1", "b1", "b2_single"],
                    "item_id": [10, 20, 30],
                }
            )
            df_parquet.to_parquet(parquet_path, index=False)

            baskets = load_baskets(processed_path=parquet_path, raw_path=raw_csv_path)
            self.assertEqual(len(baskets), 1)
            self.assertEqual(set(baskets[0]), {10, 20})

            # Remove baskets.parquet and leave only basket.parquet alias + events.csv
            parquet_path.unlink()
            df_parquet.to_parquet(alias_path, index=False)
            pd.DataFrame(
                {
                    "timestamp": [1433221332117, 1433221332118, 1433221332119],
                    "visitorid": [1, 1, 1],
                    "event": ["addtocart", "transaction", "transaction"],
                    "itemid": [100, 200, 300],
                    "transactionid": [None, 1.0, 1.0],
                }
            ).to_csv(raw_csv_path, index=False)

            with warnings.catch_warnings(record=True) as caught:
                warnings.simplefilter("always")
                fallback_baskets = load_baskets(
                    processed_path=parquet_path,
                    raw_path=raw_csv_path,
                    basket_type="session_cart",
                )
            self.assertEqual(len(fallback_baskets), 1)
            self.assertEqual(set(fallback_baskets[0]), {100, 200, 300})
            self.assertTrue(
                any("Falling back to raw CSV" in str(w.message) for w in caught),
                "Expected UserWarning when falling back to raw CSV",
            )

            with warnings.catch_warnings(record=True) as tx_caught:
                warnings.simplefilter("always")
                tx_fallback_baskets = load_baskets(
                    processed_path=parquet_path,
                    raw_path=raw_csv_path,
                    basket_type="transaction",
                )
            self.assertEqual(len(tx_fallback_baskets), 1)
            self.assertEqual(set(tx_fallback_baskets[0]), {200, 300})
            self.assertTrue(
                any("Falling back to raw CSV" in str(w.message) for w in tx_caught),
                "Expected UserWarning when falling back to raw CSV for transaction baskets",
            )


if __name__ == "__main__":
    unittest.main()
