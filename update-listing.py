#!/usr/bin/env python3
"""GitHubユーザー名を入れて index.json / index.html / source.json のURLを確定させる。
使い方: python3 update-listing.py <GitHubユーザー名>
新しいバージョンを出すときは Packages/com.garbagecan.unity-tools/package.json の
version を上げ、releases/ に zip を作り直してから実行すること（zip名は自動で拾う）。"""
import sys, json, hashlib, pathlib, urllib.parse
root = pathlib.Path(__file__).parent
user = sys.argv[1]
base = f"https://{user}.github.io/Garbage_Unity_Tools"
pkg = root/"Packages/com.garbagecan.unity-tools"
manifest = json.loads((pkg/"package.json").read_text())
ver = manifest["version"]
zip_path = root/f"releases/com.garbagecan.unity-tools-{ver}.zip"
sha = hashlib.sha256(zip_path.read_bytes()).hexdigest()
listing = {"name":"Garbage Unity Tools","author":"GARBAGECAN",
 "url":f"{base}/index.json","id":"com.garbagecan.unity-tools.listing",
 "packages":{"com.garbagecan.unity-tools":{"versions":{ver:{
   **manifest,"url":f"{base}/releases/{zip_path.name}","zipSHA256":sha}}}}}
(root/"index.json").write_text(json.dumps(listing,ensure_ascii=False,indent=2)+"\n")
for name in ["index.html","source.json"]:
    p=root/name; p.write_text(p.read_text().replace("USERNAME",user))
print("listing URL:", f"{base}/index.json")
print("Add to VCC:", "vcc://vpm/addRepo?url="+urllib.parse.quote(f"{base}/index.json",safe=""))
