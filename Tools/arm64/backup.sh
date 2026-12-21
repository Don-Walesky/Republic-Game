#!/bin/sh
set -eu
cd /var/lib/republic
umask 077
mkdir -p backups
archive=backups/$(date -u +%Y%m%dT%H%M%SZ).tgz
# World writes replace the file atomically. Roster changes require a stopped service.
tar czf "$archive.tmp" world.sav players.json
tar tzf "$archive.tmp" >/dev/null
mv "$archive.tmp" "$archive"
