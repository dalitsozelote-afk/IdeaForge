
import re
from datetime import datetime, timezone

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

        products.append({
            "product": product_name,
            "price": price,
            "currency": "MWK",
            "supplier": "Aroha Irrigation",
            "product_source": AROHA_URL,
            "checked_at": datetime.now(timezone.utc).isoformat()
        })

    return products
