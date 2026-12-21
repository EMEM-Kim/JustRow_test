#!/bin/sh
set -eu
prefix="$HOME/.cache/justrow-source"
npm install --prefix "$prefix" --no-audit --no-fund --save-exact playwright@1.58.2
"$prefix/node_modules/.bin/playwright" install --with-deps chromium
npm run missions:sync
