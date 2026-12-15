import os
import unittest
from types import SimpleNamespace
from unittest.mock import Mock, patch

from ai_assistant import (
    AIConfigurationError,
    AIProviderError,
    InventionPlan,
    generate_invention_plan,
)
from price_lookup import calculate_cost_summary, match_material_prices


def valid_plan():
    return InventionPlan.model_validate({
        "title": "Soil-aware irrigation",
        "category": "water",
        "analysis": {
            "problem": "Manual watering can miss dry soil and waste water.",
            "solution": "Use a moisture sensor to switch the pump only when needed.",
            "purpose": "Deliver water to crops when their root-zone soil is dry.",
            "improvements": ["Add a low-tank cutoff and leak checks."],
            "needs_clarification": False,
            "clarification_question": "",
        },
        "design": {
            "title": "Sensor-controlled irrigation",
            "physical_structure": "A tank feeds a pump and drip lines; a controller reads the soil probe.",
            "explanation": "The probe signals the controller, which switches the protected pump relay.",
            "components": [
                {"name": "Water tank", "purpose": "Stores irrigation water.", "role": "storage", "x": 180, "y": 260},
                {"name": "Moisture probe", "purpose": "Measures root-zone soil moisture.", "role": "sensor", "x": 760, "y": 370},
                {"name": "Controller", "purpose": "Controls watering based on the probe.", "role": "controller", "x": 520, "y": 170},
            ],
            "connections": [
                {"from_index": 1, "to_index": 2, "label": "moisture reading", "connection_type": "data"},
                {"from_index": 0, "to_index": 2, "label": "water supply", "connection_type": "material"},
            ],
            "power_sources": ["Protected low-voltage supply"],
            "sensors": ["Soil moisture probe"],
            "controllers": ["Irrigation controller"],
            "operating_sequence": ["Probe detects dry soil.", "Controller starts the pump."],
        },
        "materials": [
            {
                "name": "DC water pump",
                "specification": "0.5 HP DC submersible pump",
                "quantity": 1,
                "unit": "each",
                "reason": "Moves stored water into the irrigation line.",
                "supplier_search_terms": "0.5 HP DC submersible pump",
            },
            {
                "name": "PVC pipe",
                "specification": "20 mm irrigation pipe",
                "quantity": 12,
                "unit": "m",
                "reason": "Carries water to the crop rows.",
                "supplier_search_terms": "20 mm PVC irrigation pipe",
            },
        ],
        "build_plan": {
            "construction_steps": ["Place the tank and mount the pump safely."],
            "safety_considerations": ["Use a correctly rated isolated power supply."],
        },
    })


class OpenAIPlanTests(unittest.TestCase):
    def test_missing_api_key_fails_before_client_creation(self):
        with patch.dict(os.environ, {"OPENAI_API_KEY": ""}, clear=False), \
                patch("ai_assistant.OpenAI") as openai:
            with self.assertRaises(AIConfigurationError):
                generate_invention_plan("A useful device")
        openai.assert_not_called()

    def test_uses_responses_api_and_validates_parsed_plan(self):
        parsed = valid_plan()
        client = Mock()
        client.responses.parse.return_value = SimpleNamespace(output_parsed=parsed)

        with patch.dict(os.environ, {
            "OPENAI_API_KEY": "test-key",
            "IDEAFORGE_OPENAI_MODEL": "test-model",
            "IDEAFORGE_OPENAI_TIMEOUT_SECONDS": "12",
        }, clear=False), patch("ai_assistant.OpenAI", return_value=client) as openai:
            result, model = generate_invention_plan("An irrigation device")

        self.assertEqual(result, parsed)
        self.assertEqual(model, "test-model")
        openai.assert_called_once_with(api_key="test-key", timeout=12.0, max_retries=0)
        self.assertEqual(client.responses.parse.call_args.kwargs["model"], "test-model")
        self.assertEqual(client.responses.parse.call_args.kwargs["text_format"], InventionPlan)

    def test_invalid_component_reference_is_rejected(self):
        parsed = valid_plan()
        parsed.design.connections[0].to_index = 18
        client = Mock()
        client.responses.parse.return_value = SimpleNamespace(output_parsed=parsed)

        with patch.dict(os.environ, {"OPENAI_API_KEY": "test-key"}, clear=False), \
                patch("ai_assistant.OpenAI", return_value=client):
            with self.assertRaisesRegex(AIProviderError, "invalid component connections"):
                generate_invention_plan("An irrigation device")

    def test_provider_failure_has_safe_user_message(self):
        client = Mock()
        client.responses.parse.side_effect = RuntimeError("sensitive provider detail")

        with patch.dict(os.environ, {"OPENAI_API_KEY": "test-key"}, clear=False), \
                patch("ai_assistant.OpenAI", return_value=client):
            with self.assertRaises(AIProviderError) as raised:
                generate_invention_plan("An irrigation device")

        self.assertNotIn("sensitive provider detail", str(raised.exception))


class SupplierCostTests(unittest.TestCase):
    def setUp(self):
        self.materials = [
            {"name": "DC water pump", "specification": "0.5 HP DC submersible pump",
             "quantity": 2, "unit": "each", "reason": "moves water",
             "supplier_search_terms": "0.5 HP DC submersible pump"},
            {"name": "PVC pipe", "specification": "20 mm pipe",
             "quantity": 12, "unit": "m", "reason": "carries water",
             "supplier_search_terms": "20 mm pipe"},
        ]

    def test_only_specification_matching_supplier_items_are_priced(self):
        products = [{
            "product": "0.5 HP DC Submersible Pump",
            "price": 125000,
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_source": "https://example.test/pump",
            "checked_at": "2026-12-16T00:00:00+00:00",
        }]

        result = match_material_prices(self.materials, products)

        self.assertEqual(result[0]["unit_price"], 125000)
        self.assertEqual(result[0]["total_price"], 250000)
        self.assertEqual(result[0]["price_status"], "available")
        self.assertEqual(result[1]["price_status"], "unavailable")
        self.assertIsNone(result[1]["total_price"])
        self.assertEqual(result[0]["price_checked_at"], products[0]["checked_at"])

    def test_specification_mismatch_is_not_treated_as_a_price(self):
        result = match_material_prices(self.materials, [{
            "product": "1 HP DC Submersible Pump",
            "price": 1750000,
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_source": "https://example.test/pump",
        }])

        self.assertEqual(result[0]["price_status"], "unavailable")
        self.assertIsNone(result[0]["unit_price"])

    def test_supplier_quote_requirement_is_not_shown_as_a_price(self):
        result = match_material_prices(self.materials, [{
            "product": "0.5 HP DC Submersible Pump",
            "price": None,
            "price_status": "request_quotation",
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_source": "https://example.test/quote",
        }])

        self.assertEqual(result[0]["price_status"], "request_quotation")
        self.assertIsNone(result[0]["unit_price"])
        self.assertIsNone(result[0]["total_price"])

    def test_partial_subtotal_is_not_claimed_as_project_total(self):
        priced = match_material_prices(self.materials, [{
            "product": "0.5 HP DC Submersible Pump",
            "price": 125000,
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_source": "https://example.test/pump",
        }])

        summary = calculate_cost_summary(priced)

        self.assertEqual(summary["priced_material_subtotal"], 250000)
        self.assertEqual(summary["unpriced_item_count"], 1)
        self.assertFalse(summary["is_complete"])
        self.assertIsNone(summary["project_total"])
        self.assertIsNone(summary["labour_cost"])
        self.assertIsNone(summary["transport_cost"])


if __name__ == "__main__":
    unittest.main()
