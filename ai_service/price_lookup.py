
import re
from datetime import datetime, timezone
from decimal import Decimal
from urllib.parse import urljoin, urlparse

import requests
from bs4 import BeautifulSoup


AROHA_URL = "https://arohairrigation.com/category.php?slug=submersible-solar-pumps"


def get_arohairrigation_prices():

    response = requests.get(
        AROHA_URL,
        headers={"User-Agent": "IdeaForge Price Research"},
        timeout=20
    )

    response.raise_for_status()

    soup = BeautifulSoup(response.text, "html.parser")

    lines = [
        line.strip()
        for line in soup.get_text("\n").splitlines()
        if line.strip()
    ]

    products = []
    product_links = []
    for anchor in soup.find_all("a", href=True):
        label = " ".join(anchor.get_text(" ", strip=True).split()).casefold()
        destination = urljoin(AROHA_URL, anchor["href"])
        parsed = urlparse(destination)
        if label and parsed.scheme == "https" and parsed.hostname == "arohairrigation.com":
            product_links.append((label, destination))

    for index, line in enumerate(lines):

        price_match = re.search(
            r"MWK\s*([\d,]+)",
            line,
            re.IGNORECASE
        )

        if not price_match:
            continue

        price = int(price_match.group(1).replace(",", ""))

        # Ignore zero prices because they are not confirmed prices.
        if price <= 0:
            continue

        # Product name normally appears before its unit and price.
        product_index = index - 1

        if product_index >= 0 and lines[product_index].lower() in ["each", "unit"]:
            product_index -= 1

        if product_index < 0:
            continue

        product_name = lines[product_index]
        normalized_name = " ".join(product_name.casefold().split())
        product_link = next(
            (url for label, url in product_links if label == normalized_name or normalized_name in label),
            "",
        )

        products.append({
            "product": product_name,
            "price": price,
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_link": product_link,
            "product_source": product_link or AROHA_URL,
            "price_source": AROHA_URL,
            "checked_at": datetime.now(timezone.utc).isoformat()
        })

    return products


def match_material_prices(materials, supplier_products):
    results = []
    for material in materials:
        search_text = " ".join(
            (material.get("name", ""), material.get("specification", ""),
             material.get("supplier_search_terms", ""))
        ).casefold()
        matched = None

        if "pump" in search_text:
            requested_specs = {
                match.group(0).casefold().replace(" ", "")
                for match in re.finditer(r"\b\d+(?:\.\d+)?\s*(?:hp|v|w|l/min)\b", search_text)
            }
            for product in supplier_products:
                product_name = product.get("product", "").casefold()
                if "pump" not in product_name:
                    continue
                available_specs = {
                    match.group(0).casefold().replace(" ", "")
                    for match in re.finditer(r"\b\d+(?:\.\d+)?\s*(?:hp|v|w|l/min)\b", product_name)
                }
                if requested_specs and not requested_specs.issubset(available_specs):
                    continue
                if not requested_specs and not any(
                    word in product_name for word in ("general", "universal", "water pump")
                ):
                    continue
                if product.get("currency", "MWK") != "MWK":
                    continue
                matched = product
                break

        quantity = Decimal(str(material["quantity"]))
        is_request_quote = bool(matched and (
            matched.get("price_status") == "request_quotation"
            or matched.get("request_quotation") is True
        ))
        unit_price = (
            Decimal(str(matched["price"]))
            if matched and matched.get("price") is not None and not is_request_quote
            else None
        )
        line_total = (quantity * unit_price).quantize(Decimal("0.01")) if unit_price is not None else None
        results.append({
            **material,
            "unit_price": float(unit_price) if unit_price is not None else None,
            "total_price": float(line_total) if line_total is not None else None,
            "currency": matched.get("currency", "MWK") if matched else "MWK",
            "supplier": matched.get("supplier", "") if matched else "",
            "product_link": matched.get("product_link", "") if matched else "",
            "price_source": matched.get("price_source", matched.get("product_source", "")) if matched else "",
            "price_checked_at": matched.get("checked_at") if matched else None,
            "price_status": (
                "available" if unit_price is not None
                else "request_quotation" if is_request_quote
                else "unavailable"
            ),
        })
    return results


def calculate_cost_summary(materials):
    available = [item for item in materials if item["total_price"] is not None]
    unpriced_count = len(materials) - len(available)
    subtotal = sum(Decimal(str(item["total_price"])) for item in available)
    material_prices_complete = unpriced_count == 0
    message = (
        "All material prices were found, but labour and transport are unavailable; no project total is shown."
        if material_prices_complete
        else f"Partial material subtotal only; {unpriced_count} material price(s), labour, and transport are unavailable."
    )
    return {
        "success": True,
        "cost_title": "Material and Project Cost Summary",
        "estimate_type": "verified supplier subtotal; incomplete total where prices are unavailable",
        "currency": "MWK",
        "priced_material_subtotal": float(subtotal),
        "priced_item_count": len(available),
        "unpriced_item_count": unpriced_count,
        "labour_cost": None,
        "labour_price_status": "unavailable",
        "transport_cost": None,
        "transport_price_status": "unavailable",
        "total_estimated_cost": 0,
        "project_total": None,
        "is_complete": False,
        "message": message,
        "note": message,
    }
