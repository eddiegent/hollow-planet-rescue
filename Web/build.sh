#!/bin/bash
# Builds the browser version into Web/out, which is what the gh-pages branch holds.
# Needs Python 3 and the .NET 8 SDK with its web tools: dotnet workload install wasm-tools-net8
set -euo pipefail
cd "$(dirname "$0")"
rm -rf out && mkdir -p out/engine Bake/out
cp Site/* out/

# The rules of the game, compiled for the browser.
dotnet publish Engine/Web.csproj -c Release -v q
for f in Engine/bin/Release/net8.0/publish/wwwroot/_framework/*; do
  case "$f" in *.gz|*.br|*.pdb) ;; *) cp "$f" out/engine/ ;; esac
done

# The moon, the models and the sounds, worked out ahead of time. They are packed as text, which any host will serve.
dotnet run --project Bake -c Release -- Bake/out 5
python3 - <<'P'
import base64, json
for name in ('world', 'sounds'):
    d = open(f'Bake/out/{name}.bin', 'rb').read(); n = 900000
    json.dump([base64.b64encode(d[i:i + n]).decode() for i in range(0, len(d), n)], open(f'out/{name}-data.json', 'w'), separators=(',', ':'))
P
cp Bake/out/world.json Bake/out/sounds.json out/
touch out/.nojekyll
du -sh out
