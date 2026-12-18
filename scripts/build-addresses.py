"""Build a compact, offline address and landmark index from the local OSM extract."""
from pathlib import Path
import sys
import osmium

root = Path(sys.argv[1])
rows = set()


class Addresses(osmium.SimpleHandler):
    def collect(self, obj, way=False):
        tags = obj.tags
        house = tags.get("addr:housenumber", "")
        street = tags.get("addr:street", "")
        name = tags.get("name", "")
        if not (house and street) and not (name and any(k in tags for k in
                ("amenity", "shop", "tourism", "office", "building", "leisure", "railway", "place"))):
            return
        if way:
            if not obj.is_closed():
                return
            points = [(n.lon, n.lat) for n in obj.nodes if n.location.valid()]
            if not points:
                return
            lon, lat = [(min(axis) + max(axis)) / 2 for axis in zip(*points)]
        else:
            lon, lat = obj.location.lon, obj.location.lat
        area = ", ".join(dict.fromkeys(tags[k] for k in
            ("addr:suburb", "addr:ward", "addr:district", "addr:city") if k in tags))
        fields = [f"{lon:.6f},{lat:.6f}", name, house, street, area]
        rows.add("\t".join(" ".join(s.split()) for s in fields))

    def node(self, node):
        self.collect(node)

    def way(self, way):
        self.collect(way, True)


Addresses().apply_file(str(root / "hcm.osm.pbf"), locations=True)
if not rows:
    raise RuntimeError("Empty address index")
temp = root / "addresses.tmp"
temp.write_text("\n".join(sorted(rows)), encoding="utf-8")
temp.replace(root / "addresses.tsv")
print(f"Indexed {len(rows)} OSM locations")
