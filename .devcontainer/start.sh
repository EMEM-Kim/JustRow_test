#!/bin/sh
set -eu
# Keep the preview and its SQLite file in the same Codespace as the review test.
if ! curl -fsS http://127.0.0.1:8791/health >/dev/null 2>&1; then
  nohup node NetworkLab/server.mjs >/tmp/justrow-server.log 2>&1 </dev/null &
fi
for i in $(seq 1 60); do
  curl -fsS http://127.0.0.1:8791/health >/dev/null 2>&1 && break
  sleep 1
done
curl -fsS http://127.0.0.1:8791/health >/dev/null
if [ ! -e Records/.review-passed ]; then
  nohup sh -c 'JUSTROW_REVIEW=1 node --test Tools/personal-records.test.mjs && touch Records/.review-passed' >/tmp/justrow-review.log 2>&1 </dev/null &
fi
