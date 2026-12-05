"""Export the recipe-step table in the Excel workbook to Unity Resources JSON.

Run from the repository root:
  python Tools/export_recipe_json.py [path/to/料理データ.xlsx]

openpyxl is required. If the workbook has no 分類 column yet, it is added and
initialized from each recipe's 効果 text. Later edits to 分類 are preserved.
"""
import json
import re
import sys
from pathlib import Path

from openpyxl import load_workbook
from openpyxl.styles import Alignment, Border, Side
from openpyxl.worksheet.table import Table


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_WORKBOOK = ROOT / "outputs" / "recipe-data-20261205" / "料理データ.xlsx"
OUTPUT = ROOT / "Assets" / "Resources" / "Cooking" / "recipes.json"
CATEGORY_TO_GAME = {"攻撃系": "Attack", "回復系": "Recovery", "その他": "Other"}
ACCENTS = ["#D9835B", "#E58C45", "#6CA6A1", "#D7A56D", "#8E6E9E", "#669E78"]


def category_for_effect(effect):
    if "攻撃" in str(effect):
        return "攻撃系"
    if "回復" in str(effect):
        return "回復系"
    return "その他"


def input_kind(method):
    method = str(method or "")
    if "タイミング" in method:
        return "FryTiming"
    if "ホイール" in method:
        return "MixWheel"
    if "キー" in method:
        return "BoilKeys"
    if "左右" in method:
        return "RollAlternating"
    if "長押し" in method:
        return "Hold"
    return "Cut"


def count_for_condition(condition, kind):
    if kind not in ("Cut", "MixWheel", "RollAlternating"):
        return 1
    match = re.search(r"(\d+)\s*(?:回|目盛り)", str(condition or ""))
    return int(match.group(1)) if match else 5


def main():
    workbook = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_WORKBOOK
    if not workbook.is_absolute():
        workbook = ROOT / workbook
    book = load_workbook(workbook)
    sheet = book.active
    headers = {str(sheet.cell(5, col).value): col for col in range(2, sheet.max_column + 1)}
    category_col = headers.get("分類")
    if category_col is None:
        category_col = sheet.max_column + 1
        sheet.cell(5, category_col, "分類")
        source_category_col = headers.get("効果")
        for row in range(6, sheet.max_row + 1):
            if sheet.cell(row, 2).value:
                effect = sheet.cell(row, source_category_col).value if source_category_col else ""
                sheet.cell(row, category_col, category_for_effect(effect))
                source = sheet.cell(row, category_col - 1)
                target = sheet.cell(row, category_col)
                target._style = source._style
                target.alignment = Alignment(vertical="center", horizontal="center", wrap_text=True)
                target.border = Border(bottom=Side(style="thin", color="D9E2EA"))
    headers = {str(sheet.cell(5, col).value): col for col in range(2, sheet.max_column + 1)}
    category_letter = sheet.cell(5, headers["分類"]).column_letter
    sheet.column_dimensions[category_letter].width = 13
    sheet.cell(2, headers["分類"])._style = sheet.cell(2, headers["分類"] - 1)._style
    sheet.cell(3, headers["分類"])._style = sheet.cell(3, headers["分類"] - 1)._style
    sheet.cell(5, headers["分類"])._style = sheet.cell(5, headers["分類"] - 1)._style
    for row in range(6, sheet.max_row + 1):
        if sheet.cell(row, 2).value:
            target = sheet.cell(row, headers["分類"])
            target._style = sheet.cell(row, headers["分類"] - 1)._style
            target.alignment = Alignment(vertical="center", horizontal="center", wrap_text=True)
            target.border = Border(bottom=Side(style="thin", color="D9E2EA"))
    for table in sheet.tables.values():
        table.ref = f"B5:{category_letter}{sheet.max_row}"
    sheet.print_area = f"B2:{category_letter}{sheet.max_row}"
    book.save(workbook)

    recipes = []
    by_name = {}
    for row in range(6, sheet.max_row + 1):
        name = sheet.cell(row, headers["料理名"]).value
        if not name:
            continue
        name = str(name)
        if name not in by_name:
            category = str(sheet.cell(row, headers["分類"]).value or "その他")
            if category not in CATEGORY_TO_GAME:
                category = "その他"
            rarity_text = str(sheet.cell(row, headers["レア度"]).value or "★1")
            rarity = max(1, rarity_text.count("★"))
            recipe = {
                "name": name,
                "description": str(sheet.cell(row, headers["料理の説明"]).value or ""),
                "ingredients": str(sheet.cell(row, headers["必要素材"]).value or ""),
                "rarity": rarity,
                "tools": str(sheet.cell(row, headers["道具"]).value or ""),
                "effect": str(sheet.cell(row, headers["効果"]).value or ""),
                "accentHex": ACCENTS[len(recipes) % len(ACCENTS)],
                "category": CATEGORY_TO_GAME[category],
                "steps": [],
            }
            recipes.append(recipe)
            by_name[name] = recipe
        recipe = by_name[name]
        kind = input_kind(sheet.cell(row, headers["操作方法"]).value)
        recipe["steps"].append({
            "label": str(sheet.cell(row, headers["工程"]).value or ""),
            "input": kind,
            "mashCount": count_for_condition(sheet.cell(row, headers["操作条件"]).value, kind),
        })

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps({"recipes": recipes}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Exported {len(recipes)} recipes to {OUTPUT}")


if __name__ == "__main__":
    main()
