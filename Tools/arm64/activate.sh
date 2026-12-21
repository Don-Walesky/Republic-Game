#!/bin/sh
# Switch to an installed, immutable release. Supply a previous release to roll back.
set -eu
cd /opt/republic
case "$1" in ''|.*|*[!a-zA-Z0-9._-]*) exit 2;; esac
release="/opt/republic/releases/$1"
test -x "$release/Republic.Server"
test -s "$release/wwwroot/index.side.wasm"
previous=$(readlink -f current || true)
switch_release() {
    ln -s "$1" "current.$$"
    mv -Tf "current.$$" current
    systemctl restart republic
}
switch_release "$release"
for i in $(seq 1 30); do
    if curl -fsS --max-time 2 http://127.0.0.1:5080/health >/dev/null; then exit 0; fi
    sleep 1
done
if [ -x "$previous/Republic.Server" ]; then switch_release "$previous"; fi
exit 1
