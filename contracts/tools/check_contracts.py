"""Kiểm tra các contract. Chạy từ thư mục contracts:  python tools/check_contracts.py
Cần: pip install jsonschema

1. Mỗi file contract đúng mẫu profile-contract.schema.json.
2. Mọi tên được nhắc tới (danh sách, trường, số dư, sự kiện) đều tồn tại.
3. Chạy thử các tình huống *.tests.json và so với kết quả mong đợi.
4. Danh mục vật phẩm khớp với Character contract (vị trí mặc, vùng thân, màu, tên file).

Hàm submit() cũng là bản mô tả bằng code cho cách backend phải xử lý một sự kiện
(chỉ phần theo contract; backend còn kiểm tra token, tài khoản bị khóa, envelope, thời gian so với giờ server).
"""
import json
import math
import re
import sys
from pathlib import Path

from jsonschema import Draft202012Validator
from referencing import Registry, Resource

ROOT = Path(__file__).resolve().parent.parent
BACKDATE_TOLERANCE = 300  # giây, bù chênh lệch đồng hồ giữa các máy


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


# ---------- 2. Tên được nhắc tới phải tồn tại ----------
def check_references(c):
    errors = []
    catalogs, balances = c.get("catalogs", {}), c.get("balances", {})
    collections, events = c.get("collections", {}), c["events"]

    def need(ok, where, text):
        if not ok:
            errors.append(f"{where}: {text}")

    def check_condition(cond, payload, where):
        if not cond:
            return
        field = payload.get(cond["field"])
        need(field, where, f"when dùng trường không có: {cond['field']}")
        if field and "enum" in field and "equals" in cond:
            need(cond["equals"] in field["enum"], where, f"giá trị không có trong enum: {cond['equals']}")

    def check_from(ref, payload, where):
        field = payload.get(ref["key"], {})
        need(field.get("catalog") == ref["catalog"], where, f"trường {ref['key']} không trỏ tới danh sách {ref['catalog']}")
        for key, item in catalogs.get(ref["catalog"], {}).items():
            need(ref["property"] in item, where, f"{ref['catalog']}.{key} thiếu {ref['property']}")

    for name, b in balances.items():
        need(b["min"] <= b["start"] <= b.get("max", math.inf), f"balances.{name}", "start nằm ngoài min/max")
    for name, e in events.items():
        payload, where = e["payload"], f"events.{name}"
        for fname, f in payload.items():
            if "catalog" in f:
                need(f["catalog"] in catalogs, where, f"danh sách không có: {f['catalog']}")
            if "minimum" in f:
                need(f["minimum"] <= f["maximum"], where, f"{fname}: minimum lớn hơn maximum")
            if "maximumFrom" in f:
                check_from(f["maximumFrom"], payload, where)
        owned = e.get("rejectIfOwned")
        if owned:
            need(collections.get(owned, {}).get("event") == name, where, f"bộ sưu tập {owned} không lấy từ sự kiện này")
        resets = e.get("resets", {})
        for b in resets.get("balances", []):
            need(b in balances, where, f"số dư không có: {b}")
        for col in resets.get("collections", []):
            need(col in collections, where, f"bộ sưu tập không có: {col}")
        for ch in e.get("balanceChanges", []):
            need(ch["balance"] in balances, where, f"số dư không có: {ch['balance']}")
            check_condition(ch.get("when"), payload, where)
            a = ch["amount"]
            for key in ("field", "times"):
                if key in a:
                    f = payload.get(a[key], {})
                    need(f.get("type") in ("integer", "number"), where, f"{a[key]} không phải trường số")
                    need(f.get("minimum", 0) >= 0, where, f"{a[key]} cho phép số âm")
            if "from" in a:
                check_from(a["from"], payload, where)
    for group in ("statistics", "collections"):
        for name, s in c.get(group, {}).items():
            where = f"{group}.{name}"
            if s["event"] not in events:
                need(False, where, f"sự kiện không có: {s['event']}")
                continue
            payload = events[s["event"]]["payload"]
            check_condition(s.get("when"), payload, where)
            if group == "collections":
                need(payload.get(s["field"], {}).get("catalog") == s["catalog"], where, f"trường {s['field']} không trỏ tới danh sách {s['catalog']}")
            elif "field" in s:
                need(payload.get(s["field"], {}).get("type") in ("integer", "number"), where, f"{s['field']} không phải trường số")
    return errors


# ---------- 3. Cách xử lý một sự kiện ----------
def character_values(char, option):
    values = char["bodyTypes"] if option == "bodyType" else char["avatarOptions"].get(option)
    return None if values is None else list(values)


def platform_events():
    """Sự kiện dùng chung trong platform/v1.json, đổi characterOption thành danh sách giá trị."""
    char, events = load(ROOT / "character/v1.json"), load(ROOT / "platform/v1.json")["events"]
    for e in events.values():
        for f in e["payload"].values():
            f["enum"] = character_values(char, f.pop("characterOption"))
    return events


PLATFORM_EVENTS = platform_events()


def new_player(c):
    return {
        "last": None,  # occurredAt lớn nhất trong các sự kiện đã nhận của người chơi ở game này
        "seen": set(),
        "times": {},
        "balances": {k: b["start"] for k, b in c.get("balances", {}).items()},
        "statistics": {k: 0 for k in c["statistics"]},
        "collections": {k: [] for k in c.get("collections", {})},
    }


def matches(cond, payload):
    if not cond:
        return True
    value = payload[cond["field"]]
    return value == cond["equals"] if "equals" in cond else value >= cond["atLeast"]


def lookup(c, ref, payload):
    return c["catalogs"][ref["catalog"]][payload[ref["key"]]][ref["property"]]


def payload_ok(c, spec, payload):
    if set(payload) != set(spec):
        return False
    # Kiểm tra giá trị đơn lẻ trước, vì maximumFrom cần mã phần tử đã hợp lệ.
    for name, f in spec.items():
        v = payload[name]
        number = isinstance(v, (int, float)) and not isinstance(v, bool)
        if f["type"] == "string":
            allowed = f["enum"] if "enum" in f else c["catalogs"][f["catalog"]]
            if not isinstance(v, str) or v not in allowed:
                return False
        elif f["type"] == "boolean":
            if not isinstance(v, bool):
                return False
        elif not number or not f["minimum"] <= v <= f["maximum"] or (f["type"] == "integer" and v != int(v)):
            return False
    return all(payload[n] <= lookup(c, f["maximumFrom"], payload) for n, f in spec.items() if "maximumFrom" in f)


def amount_of(c, a, payload):
    n = a["value"] if "value" in a else payload[a["field"]] if "field" in a else lookup(c, a["from"], payload)
    n *= payload[a["times"]] if "times" in a else 1
    return math.floor(n * a.get("factor", 1) + 0.5)


def submit(c, p, event_id, kind, payload, at):
    if event_id in p["seen"]:
        return "duplicate", None
    if p["last"] is not None and at < p["last"] - BACKDATE_TOLERANCE:
        return "rejected", "OUT_OF_ORDER"
    e = c["events"].get(kind) or PLATFORM_EVENTS.get(kind)
    if e is None:
        return "rejected", "UNKNOWN_EVENT_TYPE"
    if not payload_ok(c, e["payload"], payload):
        return "rejected", "INVALID_PAYLOAD"
    times = p["times"].setdefault(kind, [])
    if any(sum(1 for t in times if at - t < r["perSeconds"]) >= r["max"] for r in e["rateLimits"]):
        return "rejected", "RATE_LIMIT"
    owned = e.get("rejectIfOwned")
    if owned and payload[c["collections"][owned]["field"]] in p["collections"][owned]:
        return "rejected", "ALREADY_OWNED"

    # Tính trên bản sao: chỉ ghi khi mọi bước đều hợp lệ.
    bal = dict(p["balances"])
    for name in e.get("resets", {}).get("balances", []):
        bal[name] = c["balances"][name]["start"]
    for ch in e.get("balanceChanges", []):
        if not matches(ch.get("when"), payload):
            continue
        name, n = ch["balance"], amount_of(c, ch["amount"], payload)
        low, high = c["balances"][name]["min"], c["balances"][name].get("max", math.inf)
        if ch["op"] == "add":
            if bal[name] + n > high:
                return "rejected", "BALANCE_LIMIT"
            bal[name] += n
        elif bal[name] - n >= low:
            bal[name] -= n
        elif ch.get("ifInsufficient") == "takeAvailable":
            bal[name] = low
        else:
            return "rejected", "INSUFFICIENT_BALANCE"

    p["seen"].add(event_id)
    p["last"] = at if p["last"] is None else max(p["last"], at)
    times.append(at)
    p["balances"] = bal
    for name in e.get("resets", {}).get("collections", []):
        p["collections"][name] = []
    for name, s in c["statistics"].items():
        if s["event"] == kind and matches(s.get("when"), payload):
            old = p["statistics"][name]
            if s["aggregation"] == "counter":
                p["statistics"][name] = old + 1
            elif s["aggregation"] == "sum":
                p["statistics"][name] = old + payload[s["field"]]
            else:
                p["statistics"][name] = max(old, payload[s["field"]])
    for name, s in c.get("collections", {}).items():
        if s["event"] == kind and matches(s.get("when"), payload) and payload[s["field"]] not in p["collections"][name]:
            p["collections"][name].append(payload[s["field"]])
    return "accepted", None


def run_scenarios(path):
    tests = load(path)
    c = load(path.parent / tests["contract"])
    errors = []
    for s in tests["scenarios"]:
        p, clock = new_player(c), 0
        for i, e in enumerate(s["events"]):
            clock = e.get("at", clock + 10)
            got = submit(c, p, e.get("id", i), e["type"], e["payload"], clock)
            want = (e["result"], e.get("reason"))
            if got != want:
                errors.append(f"{s['name']} - sự kiện {i + 1}: mong đợi {want}, nhận {got}")
        for group, values in s["expect"].items():
            for name, want in values.items():
                if p[group][name] != want:
                    errors.append(f"{s['name']} - {group}.{name}: mong đợi {want}, nhận {p[group][name]}")
    return len(tests["scenarios"]), errors


def check_items(cat, char):
    errors = []
    slots, naming = char["slots"], re.compile(char["assetNaming"]["pattern"])
    items, games = cat["items"], cat["games"]
    for iid, it in items.items():
        def need(ok, text):
            if not ok:
                errors.append(f"{iid}: {text}")

        owner = iid.split(".")[0]
        need(owner == "lifeverse" or owner in games, f"game không có trong danh mục: {owner}")
        need(it.get("recolorable", False) <= ("defaultColorId" in it), "đồ đổi màu được phải có defaultColorId")
        if "defaultColorId" in it:
            need(it["defaultColorId"] in char["itemColors"], f"màu không có: {it['defaultColorId']}")
        for r in it.get("hidesRegions", []):
            need(r in char["bodyRegions"], f"vùng thân không có: {r}")
        for body, asset in it.get("assets", {}).items():
            need(naming.match(asset), f"tên file sai quy ước: {asset}")
            need(asset.startswith(slots[it["slot"]]["assetPrefix"] + "_"), f"{asset} không khớp vị trí {it['slot']}")
            need(asset.split("_")[1] in (body.upper(), "U"), f"{asset} không dùng cho giới {body}")
        for game, d in it.get("displayOverrides", {}).items():
            need(game in games, f"game không có trong danh mục: {game}")
            if "itemId" in d:
                need(d["itemId"] in items and items[d["itemId"]].get("slot") == it.get("slot"), f"vật phẩm thay thế không hợp lệ: {d['itemId']}")
    return errors


def check_character(char):
    errors = []
    options = char["avatarOptions"]
    for key, value in char["defaultAvatar"].items():
        allowed = char["bodyTypes"] if key == "bodyType" else options[key]
        if value not in allowed:
            errors.append(f"defaultAvatar.{key}: giá trị không có: {value}")
    if set(char["defaultAvatar"]) != set(options) | {"bodyType"}:
        errors.append("defaultAvatar thiếu hoặc thừa trường")
    if len(set(char["skeleton"]["bones"])) != len(char["skeleton"]["bones"]):
        errors.append("tên xương bị trùng")
    return errors


def check_platform(platform, char):
    return [
        f"{kind}.{name}: character/v1.json không có {f['characterOption']}"
        for kind, e in platform["events"].items()
        for name, f in e["payload"].items()
        if character_values(char, f["characterOption"]) is None
    ]


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    failed = False

    def report(label, errors):
        nonlocal failed
        failed |= bool(errors)
        print(("LỖI  " if errors else "OK   ") + label)
        for e in errors:
            print("       - " + e)

    for path in sorted((ROOT / "schemas").glob("*.json")):
        Draft202012Validator.check_schema(load(path))
        report(path.name, [])
    validator = Draft202012Validator(load(ROOT / "schemas/profile-contract.schema.json"))
    contracts = [p for p in [*ROOT.glob("games/*/v*.json"), *ROOT.glob("drafts/*.json")] if ".tests." not in p.name]
    for path in sorted(contracts):
        c = load(path)
        errors = [f"{'/'.join(map(str, e.path))}: {e.message}" for e in validator.iter_errors(c)]
        report(str(path.relative_to(ROOT)), errors or check_references(c))
    char, items = load(ROOT / "character/v1.json"), load(ROOT / "items/v1.json")
    report("character/v1.json", check_character(char))
    platform = load(ROOT / "platform/v1.json")
    profile_schema = load(ROOT / "schemas/profile-contract.schema.json")
    registry = Registry().with_resource("profile-contract.schema.json", Resource.from_contents(profile_schema))
    platform_schema = Draft202012Validator(load(ROOT / "schemas/platform-contract.schema.json"), registry=registry)
    errors = [f"{'/'.join(map(str, e.path))}: {e.message}" for e in platform_schema.iter_errors(platform)]
    report("platform/v1.json", errors or check_platform(platform, char))
    item_schema = Draft202012Validator(load(ROOT / "schemas/item-catalogue.schema.json"))
    errors = [f"{'/'.join(map(str, e.path))}: {e.message}" for e in item_schema.iter_errors(items)]
    report("items/v1.json", errors or check_items(items, char))
    for path in sorted(ROOT.glob("games/*/*.tests.json")):
        count, errors = run_scenarios(path)
        report(f"{path.relative_to(ROOT)} ({count} tình huống)", errors)
    sys.exit(failed)


if __name__ == "__main__":
    main()
