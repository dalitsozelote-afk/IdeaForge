import os
import unittest
from unittest.mock import patch

from fastapi import HTTPException

from main import IdeaRequest, develop_invention
from test_ai_assistant import valid_plan


class DevelopmentEndpointTests(unittest.TestCase):
    def test_missing_openai_key_returns_explicit_unavailable_status(self):
        with patch.dict(os.environ, {"IDEAFORGE_AI_MODE": "openai", "OPENAI_API_KEY": ""}, clear=False), \
                patch("ai_assistant.OpenAI") as openai:
            with self.assertRaises(HTTPException) as raised:
                develop_invention(IdeaRequest(idea="A clear invention"))

        self.assertEqual(raised.exception.status_code, 503)
        openai.assert_not_called()

    def test_rule_based_fallback_is_explicit_and_unpriced(self):
        with patch.dict(os.environ, {"IDEAFORGE_AI_MODE": "fallback"}, clear=False):
            result = develop_invention(IdeaRequest(idea="A rainwater irrigation system"))

        self.assertEqual(result["ai_mode"], "rule_based_fallback")
        self.assertIn("OpenAI was not used", result["status"])
        self.assertTrue(result["materials"]["bill_of_materials"])
        self.assertTrue(all(
            item["price_status"] == "unavailable"
            and item["unit_price"] is None
            for item in result["materials"]["bill_of_materials"]
        ))
        self.assertIsNone(result["costs"]["project_total"])

    def test_ai_plan_and_only_catalogue_matched_prices_are_returned(self):
        plan = valid_plan()
        supplier_products = [{
            "product": "0.5 HP DC Submersible Pump",
            "price": 125000,
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_source": "https://example.test/pump",
            "checked_at": "2026-12-16T00:00:00+00:00",
        }]
        with patch.dict(os.environ, {"IDEAFORGE_AI_MODE": "openai"}, clear=False), \
                patch("main.generate_invention_plan", return_value=(plan, "test-model")), \
                patch("main.get_arohairrigation_prices", return_value=supplier_products):
            result = develop_invention(IdeaRequest(idea="A soil-aware irrigation system"))

        self.assertEqual(result["ai_mode"], "openai")
        self.assertEqual(result["analysis"]["analysis_method"], "openai_responses")
        self.assertEqual(result["design"]["blueprint_type"], "ai_layout")
        bom = result["materials"]["bill_of_materials"]
        self.assertEqual(bom[0]["total_price"], 125000)
        self.assertEqual(bom[0]["price_status"], "available")
        self.assertEqual(bom[1]["price_status"], "unavailable")
        self.assertEqual(result["costs"]["priced_material_subtotal"], 125000)
        self.assertFalse(result["costs"]["is_complete"])
        self.assertIsNone(result["costs"]["project_total"])

    def test_provider_error_is_returned_as_service_unavailable(self):
        from ai_assistant import AIProviderError

        with patch.dict(os.environ, {"IDEAFORGE_AI_MODE": "openai"}, clear=False), \
                patch("main.generate_invention_plan", side_effect=AIProviderError("OpenAI unavailable.")):
            with self.assertRaises(HTTPException) as raised:
                develop_invention(IdeaRequest(idea="A useful invention"))

        self.assertEqual(raised.exception.status_code, 503)
        self.assertIn("OpenAI unavailable", raised.exception.detail)


if __name__ == "__main__":
    unittest.main()
